using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class TraineesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==================================================================
        // عرض سجل المتدربين المقيدين مع نظام فلترة وبحث كامل
        // ==================================================================
        public ActionResult Index(string searchTerm, string statusFilter)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var query = db.GraduateApplications.AsNoTracking()
                .Include(a => a.ApplicationStatus)
                .Include(a => a.ContactInfo)
                .Include(a => a.Supervisor)
                .Where(a => a.ApplicationStatus != null &&
                           (a.ApplicationStatus.Name == "متدرب مقيد" ||
                            a.ApplicationStatus.Name == "متدرب موقوف"));

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(a =>
                    a.ArabicName.Contains(searchTerm) ||
                    a.NationalIdNumber.Contains(searchTerm) ||
                    a.TraineeSerialNo.Contains(searchTerm)
                );
            }

            if (!string.IsNullOrWhiteSpace(statusFilter))
            {
                query = query.Where(a => a.ApplicationStatus.Name == statusFilter);
            }

            var trainees = query.OrderByDescending(a => a.TrainingStartDate).ToList();

            ViewBag.SearchTerm = searchTerm;
            ViewBag.StatusFilter = statusFilter;

            ViewBag.StatusList = db.ApplicationStatuses
                                   .Where(s => s.Name == "متدرب مقيد" || s.Name == "متدرب موقوف")
                                   .Select(s => new SelectListItem { Text = s.Name, Value = s.Name })
                                   .ToList();

            return View(trainees);
        }

        public ActionResult Details(int? id)
        {
            if (!PermissionHelper.HasPermission("Trainees_View")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var trainee = db.GraduateApplications
                .Include(a => a.ContactInfo)
                .Include(a => a.Supervisor)
                .Include(a => a.ApplicationStatus)
                .FirstOrDefault(a => a.Id == id);

            if (trainee == null) return HttpNotFound();

            // 1. جلب البيانات التاريخية
            var examHistory = db.ExamEnrollments.Include(e => e.Exam.ExamType).Where(e => e.GraduateApplicationId == id).ToList();
            var oralHistory = db.OralExamEnrollments.Include(o => o.OralExamCommittee).Where(o => o.GraduateApplicationId == id).ToList();
            var researches = db.LegalResearches.Include(r => r.Decisions).Where(r => r.GraduateApplicationId == id).ToList();

            // 2. حساب الساعات
            var attendedSessions = db.TraineeAttendances.Include(a => a.Session).Where(a => a.TraineeId == id && a.Status == "حاضر").ToList();
            double completedHours = attendedSessions.Sum(s => s.Session.CreditHours);
            var reqHoursSetting = db.SystemSettings.Find("RequiredTrainingHours");
            double requiredHours = reqHoursSetting != null ? double.Parse(reqHoursSetting.SettingValue) : 100;

            // 3. حساب المدة الزمنية
            double netTrainingDays = 0;
            bool isPeriodCompleted = false;
            int totalSuspensionDays = 0;

            if (trainee.TrainingStartDate.HasValue)
            {
                var suspensions = db.TraineeSuspensions.Where(s => s.GraduateApplicationId == id && s.Status != "مرفوض").ToList();
                foreach (var s in suspensions)
                {
                    if (s.SuspensionEndDate.HasValue) totalSuspensionDays += (s.SuspensionEndDate.Value.Date - s.SuspensionStartDate.Date).Days;
                    else totalSuspensionDays += (DateTime.Now.Date - s.SuspensionStartDate.Date).Days;
                }

                netTrainingDays = (DateTime.Now.Date - trainee.TrainingStartDate.Value.Date).TotalDays - totalSuspensionDays;
                isPeriodCompleted = netTrainingDays >= 730;
            }

            // 4. تقييم الشروط الأكاديمية
            bool passedWritten = examHistory.Any(e => e.Exam.ExamType.Name.Contains("إنهاء تدريب") && e.Result == "ناجح");
            bool passedOral = oralHistory.Any(o => o.Result == "ناجح");
            bool researchCompleted = researches.Any(r => r.Status == "مكتمل" || r.Status == "مقبول");
            bool hoursCompleted = completedHours >= requiredHours;

            // 5. التقييم المالي 
            bool needsAnnualRenewal = false;
            List<int> pendingYears = new List<int>();

            if (trainee.TrainingStartDate.HasValue)
            {
                int startYear = trainee.TrainingStartDate.Value.Year;
                int currentYear = DateTime.Now.Year;

                for (int year = startYear + 1; year <= currentYear; year++)
                {
                    bool hasRenewed = db.TraineeRenewals.Any(r => r.TraineeId == id && r.RenewalYear == year);

                    if (!hasRenewed)
                    {
                        string targetYearStr = year.ToString();
                        bool hasPaidVoucher = db.PaymentVouchers.Any(v =>
                            v.GraduateApplicationId == id &&
                            v.Status == "مسدد" &&
                            v.VoucherDetails.Any(d =>
                                d.FeeType != null &&
                                d.FeeType.Name.Contains("تجديد") &&
                                (v.IssueDate.Year == year || d.Description.Contains(targetYearStr))
                            ));

                        if (hasPaidVoucher) hasRenewed = true;
                    }

                    if (!hasRenewed)
                    {
                        needsAnnualRenewal = true;
                        pendingYears.Add(year);
                    }
                }
            }

            // 6. تجهيز قائمة النواقص
            var issues = new List<string>();
            if (!isPeriodCompleted) issues.Add($"لم يكمل مدة السنتين (أنجز {Math.Floor(netTrainingDays / 30.4)} أشهر صافية).");
            if (!passedWritten) issues.Add("لم يجتز الامتحان التحريري لإنهاء التدريب.");
            if (!passedOral) issues.Add("لم يجتز الامتحان الشفوي.");
            if (!researchCompleted) issues.Add("لم يقم بإنجاز واعتماد البحث القانوني.");
            if (!hoursCompleted) issues.Add($"لم يستكمل ساعات المحاضرات المطلوبة ({completedHours}/{requiredHours}).");
            if (needsAnnualRenewal) issues.Add($"عليه متأخرات مالية (رسوم التجديد عن الأعوام: {string.Join("، ", pendingYears)}).");
            if (trainee.ApplicationStatus.Name == "متدرب موقوف") issues.Add("المتدرب موقوف إدارياً حالياً.");

            // =================================================================
            // 💡 7. الحسابات المالية الدقيقة لرسوم أداء اليمين (ديناميكية من الداتابيز)
            // =================================================================
            int age = 25; // قيمة افتراضية إذا لم يتوفر تاريخ ميلاد
            if (trainee.BirthDate != null && trainee.BirthDate != DateTime.MinValue)
            {
                var today = DateTime.Today;
                age = today.Year - trainee.BirthDate.Year;
                if (trainee.BirthDate.Date > today.AddYears(-age)) age--;
            }

            decimal pensionFee = 0;
            string pensionCategory = "";
            string ageKeyword = "";

            // 1. تحديد الفئة العمرية والقيم الافتراضية
            if (age <= 30) { pensionFee = 48; pensionCategory = "أقل من 30 سنة"; ageKeyword = "30"; }
            else if (age <= 40) { pensionFee = 72; pensionCategory = "من 31 إلى 40 سنة"; ageKeyword = "40"; }
            else if (age <= 50) { pensionFee = 96; pensionCategory = "من 41 إلى 50 سنة"; ageKeyword = "50"; }
            else if (age <= 60) { pensionFee = 144; pensionCategory = "من 51 إلى 60 سنة"; ageKeyword = "60"; }
            else { pensionFee = 192; pensionCategory = "أكثر من 60 سنة"; ageKeyword = "أكثر"; }

            var activeFees = db.FeeTypes.Where(f => f.IsActive).ToList();

            // 2. البحث عن رسوم التقاعد
            FeeType dbPensionFee = age > 60 ? activeFees.FirstOrDefault(f => f.Name.Contains("تقاعد") && (f.Name.Contains("أكثر") || f.Name.Contains("فوق") || f.Name.Contains("61")))
                                            : activeFees.FirstOrDefault(f => f.Name.Contains("تقاعد") && f.Name.Contains(ageKeyword));
            if (dbPensionFee != null) { pensionFee = dbPensionFee.DefaultAmount; pensionCategory = dbPensionFee.Name; }

            // 3. جلب الرسوم الأساسية
            decimal intimaaFee = activeFees.FirstOrDefault(f => f.Name.Contains("انتماء"))?.DefaultAmount ?? 50;
            decimal zimalahFee = activeFees.FirstOrDefault(f => f.Name.Contains("زمالة"))?.DefaultAmount ?? 20;
            decimal taawonFee = activeFees.FirstOrDefault(f => f.Name.Contains("تعاون"))?.DefaultAmount ?? 30;

            // 4. 💡 الرسوم الإضافية (براءة ذمة، تجهيزات/مصاريف اليمين)
            decimal clearanceFee = activeFees.FirstOrDefault(f => f.Name.Contains("براءة ذمة"))?.DefaultAmount ?? 0;
            decimal oathExpensesFee = activeFees.FirstOrDefault(f => f.Name.Contains("تجهيزات") || f.Name.Contains("مصاريف يمين"))?.DefaultAmount ?? 0;

            // 5. 💡 حساب غرامة التأخير (تجاوز 3 سنوات على بدء التدريب)
            int delayYears = 0;
            decimal delayFinePerYear = activeFees.FirstOrDefault(f => f.Name.Contains("غرامة تأخير"))?.DefaultAmount ?? 50;
            decimal totalDelayFine = 0;

            if (trainee.TrainingStartDate.HasValue)
            {
                var trainingDuration = DateTime.Now - trainee.TrainingStartDate.Value;
                double totalTrainingYears = trainingDuration.TotalDays / 365.25;

                if (totalTrainingYears > 3)
                {
                    delayYears = (int)Math.Floor(totalTrainingYears - 3); // حساب سنوات التأخير الكاملة بعد 3 سنوات
                    totalDelayFine = delayYears * delayFinePerYear;
                }
            }

            decimal totalOathFees = pensionFee + intimaaFee + zimalahFee + taawonFee + clearanceFee + oathExpensesFee + totalDelayFine;

            // تمرير القيم للواجهة
            ViewBag.TraineeAge = age;
            ViewBag.PensionCategory = pensionCategory;
            ViewBag.PensionFee = pensionFee;
            ViewBag.IntimaaFee = intimaaFee;
            ViewBag.ZimalahFee = zimalahFee;
            ViewBag.TaawonFee = taawonFee;
            ViewBag.ClearanceFee = clearanceFee;
            ViewBag.OathExpensesFee = oathExpensesFee;
            ViewBag.DelayYears = delayYears;
            ViewBag.TotalDelayFine = totalDelayFine;
            ViewBag.TotalOathFees = totalOathFees;

            var viewModel = new TraineeReviewViewModel
            {
                Id = trainee.Id,
                ArabicName = trainee.ArabicName,
                NationalIdNumber = trainee.NationalIdNumber,
                TraineeSerialNo = trainee.TraineeSerialNo,
                Status = trainee.ApplicationStatus.Name,
                PersonalPhotoPath = trainee.PersonalPhotoPath,
                TrainingStartDate = trainee.TrainingStartDate,
                ContactInfo = trainee.ContactInfo,
                Supervisor = trainee.Supervisor,

                IsPeriodCompleted = isPeriodCompleted,
                NetTrainingDays = netTrainingDays,
                PassedWrittenExam = passedWritten,
                PassedOralExam = passedOral,
                ResearchCompleted = researchCompleted,
                HoursCompleted = hoursCompleted,
                CompletedHours = completedHours,
                RequiredHours = requiredHours,

                NeedsAnnualRenewal = needsAnnualRenewal,
                PendingRenewalYears = pendingYears,

                IsFullyEligibleForOath = !issues.Any(),
                EligibilityIssues = issues,

                ExamHistory = examHistory,
                OralExamHistory = oralHistory,
                LegalResearches = researches
            };
            ViewBag.BoardMembers = db.BoardMembers.ToList();
            return View(viewModel);
        }

        // ==================================================================
        // دالة طباعة التقرير الشامل
        // ==================================================================
        public ActionResult PrintComprehensiveReport(int? id)
        {
            if (!PermissionHelper.HasPermission("Trainees_View")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            // نستخدم نفس الدالة المساعدة التي تبني بيانات صفحة Details
            var viewModel = BuildTraineeReviewModel(id.Value);

            if (viewModel == null) return HttpNotFound();

            // =================================================================
            // 💡 الحسابات المالية الدقيقة لرسوم أداء اليمين (ديناميكية من الداتابيز)
            // =================================================================
            var trainee = db.GraduateApplications.Find(id.Value);
            int age = 25; // قيمة افتراضية إذا لم يتوفر تاريخ ميلاد
            if (trainee.BirthDate != null && trainee.BirthDate != DateTime.MinValue)
            {
                var today = DateTime.Today;
                age = today.Year - trainee.BirthDate.Year;
                if (trainee.BirthDate.Date > today.AddYears(-age)) age--;
            }

            decimal pensionFee = 0;
            string pensionCategory = "";
            string ageKeyword = "";

            // 1. تحديد الفئة العمرية والقيم الافتراضية
            if (age <= 30) { pensionFee = 48; pensionCategory = "أقل من 30 سنة"; ageKeyword = "30"; }
            else if (age <= 40) { pensionFee = 72; pensionCategory = "من 31 إلى 40 سنة"; ageKeyword = "40"; }
            else if (age <= 50) { pensionFee = 96; pensionCategory = "من 41 إلى 50 سنة"; ageKeyword = "50"; }
            else if (age <= 60) { pensionFee = 144; pensionCategory = "من 51 إلى 60 سنة"; ageKeyword = "60"; }
            else { pensionFee = 192; pensionCategory = "أكثر من 60 سنة"; ageKeyword = "أكثر"; }

            var activeFees = db.FeeTypes.Where(f => f.IsActive).ToList();

            // 2. البحث عن رسوم التقاعد
            FeeType dbPensionFee = age > 60 ? activeFees.FirstOrDefault(f => f.Name.Contains("تقاعد") && (f.Name.Contains("أكثر") || f.Name.Contains("فوق") || f.Name.Contains("61")))
                                            : activeFees.FirstOrDefault(f => f.Name.Contains("تقاعد") && f.Name.Contains(ageKeyword));
            if (dbPensionFee != null) { pensionFee = dbPensionFee.DefaultAmount; pensionCategory = dbPensionFee.Name; }

            // 3. جلب الرسوم الأساسية
            decimal intimaaFee = activeFees.FirstOrDefault(f => f.Name.Contains("انتماء"))?.DefaultAmount ?? 50;
            decimal zimalahFee = activeFees.FirstOrDefault(f => f.Name.Contains("زمالة"))?.DefaultAmount ?? 20;
            decimal taawonFee = activeFees.FirstOrDefault(f => f.Name.Contains("تعاون"))?.DefaultAmount ?? 30;

            // 4. الرسوم الإضافية (براءة ذمة، تجهيزات/مصاريف اليمين)
            decimal clearanceFee = activeFees.FirstOrDefault(f => f.Name.Contains("براءة ذمة"))?.DefaultAmount ?? 0;
            decimal oathExpensesFee = activeFees.FirstOrDefault(f => f.Name.Contains("تجهيزات") || f.Name.Contains("مصاريف يمين"))?.DefaultAmount ?? 0;

            // 5. حساب التجديدات المتأخرة
            decimal renewalFeeBase = activeFees.FirstOrDefault(f => f.Name.Contains("تجديد رسوم التدريب") || f.Name.Contains("تجديد"))?.DefaultAmount ?? 0;
            decimal totalRenewalFees = viewModel.PendingRenewalYears.Count * renewalFeeBase;

            // 6. حساب غرامة التأخير (تجاوز 3 سنوات على بدء التدريب)
            int delayYears = 0;
            decimal delayFinePerYear = activeFees.FirstOrDefault(f => f.Name.Contains("غرامة تأخير"))?.DefaultAmount ?? 50;
            decimal totalDelayFine = 0;

            if (trainee.TrainingStartDate.HasValue)
            {
                var trainingDuration = DateTime.Now - trainee.TrainingStartDate.Value;
                double totalTrainingYears = trainingDuration.TotalDays / 365.25;

                if (totalTrainingYears > 3)
                {
                    delayYears = (int)Math.Floor(totalTrainingYears - 3);
                    totalDelayFine = delayYears * delayFinePerYear;
                }
            }

            decimal totalOathFees = pensionFee + intimaaFee + zimalahFee + taawonFee + clearanceFee + oathExpensesFee + totalDelayFine + totalRenewalFees;

            // تمرير القيم للواجهة عبر ViewBag
            ViewBag.TraineeAge = age;
            ViewBag.PensionCategory = pensionCategory;
            ViewBag.PensionFee = pensionFee;
            ViewBag.IntimaaFee = intimaaFee;
            ViewBag.ZimalahFee = zimalahFee;
            ViewBag.TaawonFee = taawonFee;
            ViewBag.ClearanceFee = clearanceFee;
            ViewBag.OathExpensesFee = oathExpensesFee;
            ViewBag.DelayYears = delayYears;
            ViewBag.TotalDelayFine = totalDelayFine;
            ViewBag.PendingRenewalCount = viewModel.PendingRenewalYears.Count;
            ViewBag.TotalRenewalFees = totalRenewalFees;
            ViewBag.TotalOathFees = totalOathFees;

            return View(viewModel);
        }

        // ==================================================================
        // دالة مساعدة لبناء موديل التقييم (تستخدم في Details و Print)
        // ==================================================================
        private TraineeReviewViewModel BuildTraineeReviewModel(int id)
        {
            var trainee = db.GraduateApplications
                .Include(a => a.ContactInfo)
                .Include(a => a.Supervisor)
                .Include(a => a.ApplicationStatus)
                .FirstOrDefault(a => a.Id == id);

            if (trainee == null) return null;

            // 1. جلب البيانات التاريخية
            var examHistory = db.ExamEnrollments.Include(e => e.Exam.ExamType).Where(e => e.GraduateApplicationId == id).ToList();
            var oralHistory = db.OralExamEnrollments.Include(o => o.OralExamCommittee).Where(o => o.GraduateApplicationId == id).ToList();
            var researches = db.LegalResearches.Include(r => r.Decisions).Where(r => r.GraduateApplicationId == id).ToList();

            // 2. حساب الساعات
            var attendedSessions = db.TraineeAttendances.Include(a => a.Session).Where(a => a.TraineeId == id && a.Status == "حاضر").ToList();
            double completedHours = attendedSessions.Sum(s => s.Session.CreditHours);
            var reqHoursSetting = db.SystemSettings.Find("RequiredTrainingHours");
            double requiredHours = reqHoursSetting != null ? double.Parse(reqHoursSetting.SettingValue) : 100;

            // 3. حساب المدة الزمنية
            double netTrainingDays = 0;
            bool isPeriodCompleted = false;
            int totalSuspensionDays = 0;

            if (trainee.TrainingStartDate.HasValue)
            {
                var suspensions = db.TraineeSuspensions.Where(s => s.GraduateApplicationId == id && s.Status != "مرفوض").ToList();
                foreach (var s in suspensions)
                {
                    if (s.SuspensionEndDate.HasValue) totalSuspensionDays += (s.SuspensionEndDate.Value.Date - s.SuspensionStartDate.Date).Days;
                    else totalSuspensionDays += (DateTime.Now.Date - s.SuspensionStartDate.Date).Days;
                }

                netTrainingDays = (DateTime.Now.Date - trainee.TrainingStartDate.Value.Date).TotalDays - totalSuspensionDays;
                isPeriodCompleted = netTrainingDays >= 730;
            }

            // 4. تقييم الشروط الأكاديمية
            bool passedWritten = examHistory.Any(e => e.Exam.ExamType.Name.Contains("إنهاء تدريب") && e.Result == "ناجح");
            bool passedOral = oralHistory.Any(o => o.Result == "ناجح");
            bool researchCompleted = researches.Any(r => r.Status == "مكتمل" || r.Status == "مقبول");
            bool hoursCompleted = completedHours >= requiredHours;

            // 5. التقييم المالي 
            bool needsAnnualRenewal = false;
            List<int> pendingYears = new List<int>();

            if (trainee.TrainingStartDate.HasValue)
            {
                int startYear = trainee.TrainingStartDate.Value.Year;
                int currentYear = DateTime.Now.Year;

                for (int year = startYear + 1; year <= currentYear; year++)
                {
                    bool hasRenewed = db.TraineeRenewals.Any(r => r.TraineeId == id && r.RenewalYear == year);
                    if (!hasRenewed)
                    {
                        string targetYearStr = year.ToString();
                        bool hasPaidVoucher = db.PaymentVouchers.Any(v =>
                            v.GraduateApplicationId == id &&
                            v.Status == "مسدد" &&
                            v.VoucherDetails.Any(d =>
                                d.FeeType != null &&
                                d.FeeType.Name.Contains("تجديد") &&
                                (v.IssueDate.Year == year || d.Description.Contains(targetYearStr))
                            ));

                        if (hasPaidVoucher) hasRenewed = true;
                    }

                    if (!hasRenewed)
                    {
                        needsAnnualRenewal = true;
                        pendingYears.Add(year);
                    }
                }
            }

            // 6. تجهيز قائمة النواقص
            var issues = new List<string>();
            if (!isPeriodCompleted) issues.Add($"لم يكمل مدة السنتين (أنجز {Math.Floor(netTrainingDays / 30.4)} أشهر صافية).");
            if (!passedWritten) issues.Add("لم يجتز الامتحان التحريري لإنهاء التدريب.");
            if (!passedOral) issues.Add("لم يجتز الامتحان الشفوي.");
            if (!researchCompleted) issues.Add("لم يقم بإنجاز واعتماد البحث القانوني.");
            if (!hoursCompleted) issues.Add($"لم يستكمل ساعات المحاضرات المطلوبة ({completedHours}/{requiredHours}).");
            if (needsAnnualRenewal) issues.Add($"عليه متأخرات مالية (رسوم التجديد عن الأعوام: {string.Join("، ", pendingYears)}).");
            if (trainee.ApplicationStatus.Name == "متدرب موقوف") issues.Add("المتدرب موقوف إدارياً حالياً.");

            return new TraineeReviewViewModel
            {
                Id = trainee.Id,
                ArabicName = trainee.ArabicName,
                NationalIdNumber = trainee.NationalIdNumber,
                TraineeSerialNo = trainee.TraineeSerialNo,
                Status = trainee.ApplicationStatus.Name,
                PersonalPhotoPath = trainee.PersonalPhotoPath,
                TrainingStartDate = trainee.TrainingStartDate,
                ContactInfo = trainee.ContactInfo,
                Supervisor = trainee.Supervisor,

                IsPeriodCompleted = isPeriodCompleted,
                NetTrainingDays = netTrainingDays,
                PassedWrittenExam = passedWritten,
                PassedOralExam = passedOral,
                ResearchCompleted = researchCompleted,
                HoursCompleted = hoursCompleted,
                CompletedHours = completedHours,
                RequiredHours = requiredHours,

                NeedsAnnualRenewal = needsAnnualRenewal,
                PendingRenewalYears = pendingYears,

                IsFullyEligibleForOath = !issues.Any(),
                EligibilityIssues = issues,

                ExamHistory = examHistory,
                OralExamHistory = oralHistory,
                LegalResearches = researches
            };
        }

 
        // ==================================================================
        // دالة طباعة نموذج إنهاء التدريب (الـ 6 أوراق مع قرار المجلس)
        // ==================================================================
        public ActionResult PrintCompletionForm(int? id)
        {
            if (!PermissionHelper.HasPermission("Trainees_View")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var viewModel = BuildTraineeReviewModel(id.Value);
            if (viewModel == null) return HttpNotFound();

            var trainee = db.GraduateApplications.Find(id.Value);
            int age = 25;
            if (trainee.BirthDate != null && trainee.BirthDate != DateTime.MinValue)
            {
                var today = DateTime.Today;
                age = today.Year - trainee.BirthDate.Year;
                if (trainee.BirthDate.Date > today.AddYears(-age)) age--;
            }

            decimal pensionFee = 0;
            string pensionCategory = "";
            string ageKeyword = "";

            if (age <= 30) { pensionFee = 48; pensionCategory = "أقل من 30 سنة"; ageKeyword = "30"; }
            else if (age <= 40) { pensionFee = 72; pensionCategory = "من 31 إلى 40 سنة"; ageKeyword = "40"; }
            else if (age <= 50) { pensionFee = 96; pensionCategory = "من 41 إلى 50 سنة"; ageKeyword = "50"; }
            else if (age <= 60) { pensionFee = 144; pensionCategory = "من 51 إلى 60 سنة"; ageKeyword = "60"; }
            else { pensionFee = 192; pensionCategory = "أكثر من 60 سنة"; ageKeyword = "أكثر"; }

            var activeFees = db.FeeTypes.Where(f => f.IsActive).ToList();
            FeeType dbPensionFee = age > 60 ? activeFees.FirstOrDefault(f => f.Name.Contains("تقاعد") && (f.Name.Contains("أكثر") || f.Name.Contains("فوق") || f.Name.Contains("61")))
                                            : activeFees.FirstOrDefault(f => f.Name.Contains("تقاعد") && f.Name.Contains(ageKeyword));

            if (dbPensionFee != null) { pensionFee = dbPensionFee.DefaultAmount; pensionCategory = dbPensionFee.Name; }

            decimal intimaaFee = activeFees.FirstOrDefault(f => f.Name.Contains("انتماء"))?.DefaultAmount ?? 50;
            decimal zimalahFee = activeFees.FirstOrDefault(f => f.Name.Contains("زمالة"))?.DefaultAmount ?? 20;
            decimal taawonFee = activeFees.FirstOrDefault(f => f.Name.Contains("تعاون"))?.DefaultAmount ?? 30;

            ViewBag.TraineeAge = age;
            ViewBag.PensionCategory = pensionCategory;
            ViewBag.PensionFee = pensionFee;
            ViewBag.IntimaaFee = intimaaFee;
            ViewBag.ZimalahFee = zimalahFee;
            ViewBag.TaawonFee = taawonFee;
            ViewBag.TotalOathFees = pensionFee + intimaaFee + zimalahFee + taawonFee;

            // 💡 التعديل هنا: جلب أعضاء المجلس الفعالين مرتبين حسب الأولوية وتمريرهم للواجهة
            ViewBag.BoardMembers = db.BoardMembers.Where(b => b.IsActive).OrderBy(b => b.DisplayOrder).ToList();

            return View(viewModel);
        }
        [HttpGet]
        public ActionResult PrintCertificate(int id, int boardMemberId)
        {
            // جلب بيانات المتدرب من الداتابيز
            var trainee = db.GraduateApplications
                .Include(t => t.ApplicationStatus)
                .Include(t => t.Supervisor)
                .FirstOrDefault(t => t.Id == id);

            if (trainee == null) return HttpNotFound();

            // جلب بيانات عضو المجلس الموقع
            var boardMember = db.BoardMembers.Find(boardMemberId);
            string signatoryName = boardMember?.Name ?? "عبد العزيز الغلاييني المحامي";
            string signatoryTitle = boardMember?.Title ?? "نائب نقيب المحامين";

            // التحقق من الامتحانات والأبحاث
            bool hasWritten = db.ExamEnrollments.Any(e => e.GraduateApplicationId == id && e.Exam.ExamType.Name.Contains("إنهاء تدريب") && e.Result == "ناجح");
            bool hasOral = db.OralExamEnrollments.Any(o => o.GraduateApplicationId == id && o.Result == "ناجح");
            bool hasResearch = db.LegalResearches.Any(r => r.GraduateApplicationId == id && (r.Status == "مكتمل" || r.Status == "مقبول"));

            // جلب تاريخ الإيقاف (إذا كان موقوفاً)
            DateTime? suspensionDate = null;
            if (trainee.ApplicationStatus.Name == "متدرب موقوف")
            {
                var suspensionRequest = db.SupervisorChangeRequests
                    .Where(r => r.TraineeId == id && r.RequestType == "وقف" && r.Status == "مكتمل")
                    .OrderByDescending(r => r.RequestDate)
                    .FirstOrDefault();
                suspensionDate = suspensionRequest?.RequestDate;
            }

            var viewModel = new TraineeCertificateViewModel
            {
                CertificateId = $"CERT-{DateTime.Now.Year}-{id}", // رقم تسلسلي
                TraineeName = trainee.ArabicName,
                NationalId = trainee.NationalIdNumber,
                SupervisorName = trainee.Supervisor?.ArabicName,
                TrainingStartDate = trainee.TrainingStartDate,
                TraineeStatus = trainee.ApplicationStatus?.Name,
                SuspensionDate = suspensionDate,
                PassedWrittenExam = hasWritten,
                PassedOralExam = hasOral,
                CompletedResearch = hasResearch,
                IssueDate = DateTime.Now,
                BoardMemberName = signatoryName,
                BoardMemberTitle = signatoryTitle
            };

            return View(viewModel);
        }

        [HttpGet]
        public ActionResult PrintIDCard(int id, int boardMemberId)
        {
            // التأكد من الصلاحيات
            if (!PermissionHelper.HasPermission("GraduateApplications_View")) return RedirectToAction("AccessDenied", "AdminLogin");

            // جلب بيانات المتدرب مع تضمين المشرف والمؤهلات التعليمية
            var trainee = db.GraduateApplications
                .Include(t => t.Supervisor)
                .Include(t => t.Qualifications) // مهم لجلب الجامعة
                .FirstOrDefault(t => t.Id == id);

            if (trainee == null) return HttpNotFound();

            var boardMember = db.BoardMembers.Find(boardMemberId);
            int currentYear = DateTime.Now.Year;

            // جلب اسم الجامعة من أول مؤهل علمي مضاف (Bachelor عادة)
            var universityName = trainee.Qualifications?.FirstOrDefault()?.UniversityName ?? "غير محددة";

            var viewModel = new TraineeIDCardViewModel
            {
                TraineeName = trainee.ArabicName,
                NationalId = trainee.NationalIdNumber,
                SupervisorName = trainee.Supervisor?.ArabicName ?? "غير محدد",

                // 💡 التعديل بناءً على الموديل الجديد:
                University = universityName,
                Governorate = trainee.OfficeCity ?? "غزة", // استخدام مدينة المكتب كبديل للمحافظة

                TrainingStartDate = trainee.TrainingStartDate,
                ValidUntil = new DateTime(currentYear, 12, 31),
                PersonalPhotoPath = trainee.PersonalPhotoPath,
                BoardMemberName = boardMember?.Name ?? "صافي الدحدوح",
                BoardMemberTitle = boardMember?.Title ?? "نائب نقيب المحامين",
                CurrentYear = currentYear
            };

            return View(viewModel);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}