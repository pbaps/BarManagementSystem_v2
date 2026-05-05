using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Members.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("LogOff", "Account");
            }

            int userId = Convert.ToInt32(Session["UserId"]);

            // 💡 السحر هنا: جلب ملف العضو من قاعدة البيانات فوراً 💡
            var application = db.GraduateApplications
                                .Include(a => a.ApplicationStatus)
                                .Include(a => a.ContactInfo)
                                .Include(a => a.Supervisor)
                                .FirstOrDefault(a => a.UserId == userId);

            if (application == null) return RedirectToAction("LogOff", "Account");

            string statusName = application.ApplicationStatus?.Name ?? "";

            // =========================================================
            // 💡 1. توجيه المحامي المزاول (Advocate) 💡
            // =========================================================
            if (statusName.Contains("مزاول"))
            {
                // 1. المطالبات المالية الحالية
                var activeVoucherStatuses = new[] { "بانتظار الدفع", "غير مسدد", "صادر", "بانتظار التدقيق المالي" };
                ViewBag.PendingVouchers = db.PaymentVouchers
                    .Include(v => v.VoucherDetails.Select(d => d.FeeType))
                    .Where(v => v.GraduateApplicationId == application.Id && activeVoucherStatuses.Contains(v.Status))
                    .OrderByDescending(v => v.IssueDate)
                    .ToList();

                // 2. جلب إيصالات السداد الرسمية
                ViewBag.PaidReceipts = db.Receipts
                    .Include(r => r.PaymentVoucher)
                    .Where(r => r.PaymentVoucher.GraduateApplicationId == application.Id)
                    .OrderByDescending(r => r.CreationDate)
                    .ToList();

                // جلب اشتراكات المحامي في الامتحانات (وظيفية أو غيرها)
                ViewBag.MyExamEnrollments = db.ExamEnrollments
                    .Include(e => e.Exam.ExamType)
                    .Where(e => e.GraduateApplicationId == application.Id)
                    .OrderByDescending(e => e.Exam.StartTime)
                    .ToList();

                // 3. تحديد السنوات المتأخرة في ذمته
                List<int> pendingYears = new List<int>();
                if (application.PracticeStartDate.HasValue)
                {
                    int startYear = application.PracticeStartDate.Value.Year;
                    int currentYear = DateTime.Now.Year;
                    for (int year = startYear; year <= currentYear; year++)
                    {
                        string targetYearStr = year.ToString();
                        bool hasPaidVoucher = db.PaymentVouchers.Any(v =>
                            v.GraduateApplicationId == application.Id && v.Status == "مسدد" &&
                            v.VoucherDetails.Any(d => d.FeeType != null && d.FeeType.Name.Contains("تجديد") && (v.IssueDate.Year == year || d.Description.Contains(targetYearStr))));

                        if (!hasPaidVoucher) pendingYears.Add(year);
                    }
                }
                ViewBag.PendingYears = pendingYears;

                // 4. فحص وجود اختبارات وظيفية متاحة للمحامي
                ViewBag.AvailableFunctionalExams = db.Exams.Count(e => e.IsActive && e.EndTime > DateTime.Now && e.ExamType.Name == "اختبار وظيفي");


                // 💡 تأسيس 1: جلب المتدربين المسجلين على اسم هذا المحامي
                // =========================================================
                // 💡 التحديث الجديد: المتدربين (الحاليين + السجل التاريخي)
                // =========================================================

                // 1. المتدربين الحاليين (الذين المشرف الحالي لهم هو هذا المحامي)
                ViewBag.ActiveTrainees = db.GraduateApplications
                    .Include(t => t.ApplicationStatus)
                    .Where(t => t.SupervisorId == application.Id)
                    .ToList();

                // 2. المتدربين السابقين (الذين انتقلوا - نجلبهم من طلبات النقل السابقة التي كان هو المشرف القديم فيها)
                var historicalTraineeIds = db.SupervisorChangeRequests
                    .Where(req => req.OldSupervisorId == application.Id && req.Status == "موافق عليه" || req.Status.Contains("مكتمل"))
                    .Select(req => req.TraineeId)
                    .Distinct()
                    .ToList();

                // جلب بياناتهم بشرط ألا يكون هو المشرف الحالي لهم (لضمان عدم التكرار إذا عادوا له)
                ViewBag.HistoricalTrainees = db.GraduateApplications
                    .Include(t => t.ApplicationStatus)
                    .Where(t => historicalTraineeIds.Contains(t.Id) && t.SupervisorId != application.Id)
                    .ToList();

                // =========================================================
                // 💡 التأسيس 3: تجميع كافة اللجان والمهام في قائمة واحدة ذكية
                // =========================================================
                var myTasks = new List<Tuple<string, string, string, string, string>>();
                // العناصر: (اسم اللجنة، نوعها، صفة المحامي، أيقونة معبرة، رابط الإدارة)

                // أ. اللجان العامة ولجان الشكاوى والتأديب
                var generalCommittees = db.CommitteePanelMembers.Include(c => c.Committee)
                    .Where(c => c.LawyerId == application.Id && c.IsActive).ToList();
                foreach (var c in generalCommittees)
                {
                    myTasks.Add(Tuple.Create(
                        c.Committee.Name,
                        "لجنة نقابية / شكاوى",
                        c.Role,
                        "bi-hammer text-danger",
                        Url.Action("GeneralCommittee", "MyCommittees", new { area = "Members", id = c.CommitteeId })
                    ));
                }

                // ب. لجان مناقشة الأبحاث
                var researchCommittees = db.CommitteeMembers.Include(c => c.DiscussionCommittee)
                    .Where(c => c.MemberLawyerId == application.Id).ToList();
                foreach (var c in researchCommittees)
                {
                    myTasks.Add(Tuple.Create(
                        c.DiscussionCommittee.CommitteeName,
                        "لجنة مناقشة أبحاث",
                        c.Role,
                        "bi-journal-check text-info",
                        Url.Action("ResearchCommittee", "MyCommittees", new { area = "Members", id = c.DiscussionCommitteeId })
                    ));
                }

                // ج. لجان الاختبار الشفوي
                var oralCommittees = db.OralExamCommitteeMembers.Include(c => c.OralExamCommittee)
                    .Where(c => c.MemberLawyerId == application.Id).ToList();
                foreach (var c in oralCommittees)
                {
                    myTasks.Add(Tuple.Create(
                        c.OralExamCommittee.CommitteeName,
                        "لجنة اختبار شفوي",
                        c.Role,
                        "bi-mic-fill text-warning",
                        Url.Action("OralCommittee", "MyCommittees", new { area = "Members", id = c.OralExamCommitteeId })
                    ));
                }

                // د. مهام تصحيح الامتحانات (نفترض إضافة الشرط هنا لاحقاً عند برمجة جدول المصححين)
                // myTasks.Add(Tuple.Create("امتحان مزاولة دورة 2026", "مصحح أسئلة مقالية", "مصحح معتمد", "bi-pen-fill text-primary", Url.Action("GradeExam", "MyCommittees")));

                ViewBag.MyCommitteeTasks = myTasks;



                // 👈 توجيه لـ واجهة المحامي المزاول
                return View("AdvocateDashboard", application);
            }
            // =========================================================
            // 💡 2. توجيه المتدربين والخريجين الجدد (Graduate/Trainee) 💡
            // =========================================================
            else
            {
                if (statusName == "متدرب غير مستكمل" || statusName == "طلب جديد")
                {
                    return RedirectToAction("CompleteProfile", "MyProfile");
                }

                // 1. جلب الامتحانات الفعالة
                ViewBag.ActiveExams = db.ExamEnrollments
                    .Include(e => e.Exam)
                    .Where(e => e.GraduateApplicationId == application.Id && e.Exam.IsActive && e.Exam.EndTime > DateTime.Now)
                    .ToList();

                // 2. المطالبات المالية الحالية
                var activeVoucherStatuses = new[] { "بانتظار الدفع", "غير مسدد", "صادر", "بانتظار التدقيق المالي" };
                ViewBag.PendingVouchers = db.PaymentVouchers
                    .Include(v => v.VoucherDetails.Select(d => d.FeeType))
                    .Where(v => v.GraduateApplicationId == application.Id && activeVoucherStatuses.Contains(v.Status))
                    .OrderByDescending(v => v.IssueDate)
                    .ToList();

                // 3. جلب إيصالات السداد الرسمية
                ViewBag.PaidReceipts = db.Receipts
                    .Include(r => r.PaymentVoucher)
                    .Where(r => r.PaymentVoucher.GraduateApplicationId == application.Id)
                    .OrderByDescending(r => r.CreationDate)
                    .ToList();

                // 4. جلب أي طلب إداري نشط
                ViewBag.ActiveRequest = db.SupervisorChangeRequests
                    .FirstOrDefault(r => r.TraineeId == application.Id &&
                                         (r.Status == "قيد المراجعة" || r.Status == "قيد المراجعة (دفع مؤجل)" || r.Status == "بانتظار دفع الرسوم"));

                // 5. إحصائيات التدريب
                ViewBag.AttendedHours = db.TraineeAttendances.Where(a => a.TraineeId == application.Id && a.Status == "حاضر")
                                          .Sum(a => (double?)a.Session.CreditHours) ?? 0;

                ViewBag.LatestResearch = db.LegalResearches
                                           .Include(r => r.Decisions)
                                           .Where(r => r.GraduateApplicationId == application.Id)
                                           .OrderByDescending(r => r.SubmissionDate)
                                           .FirstOrDefault();

                // 6. تقييم أهلية "أداء اليمين" 
                bool isEligibleForOath = false;
                bool hasActiveOathRequest = db.OathRequests.Any(r => r.GraduateApplicationId == application.Id && r.Status != "مرفوض");

                var reqHoursSetting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "RequiredTrainingHours");
                double requiredHours = reqHoursSetting != null ? double.Parse(reqHoursSetting.SettingValue) : 100;
                bool hoursCompleted = (ViewBag.AttendedHours >= requiredHours);

                var research = ViewBag.LatestResearch as LegalResearch;
                bool researchCompleted = (research != null && (research.Status == "مكتمل" || research.Status == "مقبول"));

                var writtenExamPassed = db.ExamEnrollments.Any(e => e.GraduateApplicationId == application.Id && e.Exam.ExamType.Name.Contains("إنهاء تدريب") && e.Result == "ناجح");
                var oralExamPassed = db.OralExamEnrollments.Any(o => o.GraduateApplicationId == application.Id && o.Result == "ناجح");

                bool isPeriodCompleted = false;
                if (application.TrainingStartDate.HasValue)
                {
                    double totalDays = (DateTime.Now.Date - application.TrainingStartDate.Value.Date).TotalDays;
                    isPeriodCompleted = totalDays >= 730;
                }

                if (statusName == "متدرب مقيد" && isPeriodCompleted && hoursCompleted && researchCompleted && writtenExamPassed && oralExamPassed && !hasActiveOathRequest)
                {
                    isEligibleForOath = true;
                }

                ViewBag.IsEligibleForOath = isEligibleForOath;
                ViewBag.HasActiveOathRequest = hasActiveOathRequest;
                ViewBag.OathRequestDetails = db.OathRequests.OrderByDescending(r => r.RequestDate).FirstOrDefault(r => r.GraduateApplicationId == application.Id);

                // 👈 توجيه لـ واجهة المتدرب
                return View("GraduateDashboard", application);
            }
        }

        // =========================================================
        // دالة رفع طلب إنهاء التدريب (نموذج الـ 7 ورقات) 
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SubmitOathRequest(HttpPostedFileBase CompletionFormFile)
        {
            int userId = Convert.ToInt32(Session["UserId"]);
            var application = db.GraduateApplications.FirstOrDefault(a => a.UserId == userId);
            if (application == null) return RedirectToAction("LogOff", "Account");

            if (db.OathRequests.Any(r => r.GraduateApplicationId == application.Id && r.Status != "مرفوض"))
            {
                TempData["ErrorMessage"] = "لديك طلب أداء يمين قيد المعالجة بالفعل.";
                return RedirectToAction("Index");
            }

            if (CompletionFormFile != null && CompletionFormFile.ContentLength > 0)
            {
                try
                {
                    string uploadDir = Server.MapPath("~/Uploads/Trainees/" + application.NationalIdNumber + "/OathForms");
                    if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                    string ext = Path.GetExtension(CompletionFormFile.FileName);
                    string fileName = $"OathForm_{application.Id}_{Guid.NewGuid()}{ext}";
                    string filePath = Path.Combine(uploadDir, fileName);
                    CompletionFormFile.SaveAs(filePath);

                    var oathRequest = new OathRequest
                    {
                        GraduateApplicationId = application.Id,
                        RequestDate = DateTime.Now,
                        Status = "بانتظار تدقيق النقابة",
                        CompletionFormPath = $"/Uploads/Trainees/{application.NationalIdNumber}/OathForms/{fileName}"
                    };

                    db.OathRequests.Add(oathRequest);

                    var newStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "بانتظار تدقيق التخرج");
                    if (newStatus != null)
                    {
                        application.ApplicationStatusId = newStatus.Id;
                        db.Entry(application).State = EntityState.Modified;
                    }

                    db.SaveChanges();
                    TempData["SuccessMessage"] = "تم رفع طلب إنهاء التدريب وأداء اليمين بنجاح. الملف الآن قيد التدقيق لدى النقابة.";
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = "حدث خطأ أثناء رفع الملف: " + ex.Message;
                }
            }
            else
            {
                TempData["ErrorMessage"] = "يرجى اختيار ملف نموذج إنهاء التدريب (PDF/صورة) قبل الضغط على إرسال.";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadReceipt(int voucherId, IEnumerable<HttpPostedFileBase> ReceiptFiles)
        {
            int userId = Convert.ToInt32(Session["UserId"]);
            var application = db.GraduateApplications.FirstOrDefault(a => a.UserId == userId);
            if (application == null) return RedirectToAction("LogOff", "Account");

            var voucher = db.PaymentVouchers.FirstOrDefault(v => v.Id == voucherId && v.GraduateApplicationId == application.Id);
            if (voucher == null) return HttpNotFound();

            if (ReceiptFiles != null && ReceiptFiles.Any(f => f != null && f.ContentLength > 0))
            {
                string uploadDir = Server.MapPath("~/Uploads/Trainees/" + application.NationalIdNumber + "/Receipts");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                List<string> savedPaths = new List<string>();

                if (!string.IsNullOrEmpty(voucher.UploadedReceiptPath))
                {
                    savedPaths.AddRange(voucher.UploadedReceiptPath.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                }

                foreach (var file in ReceiptFiles)
                {
                    if (file != null && file.ContentLength > 0)
                    {
                        string ext = Path.GetExtension(file.FileName);
                        string fileName = $"Receipt_{voucher.Id}_{Guid.NewGuid()}{ext}";
                        string filePath = Path.Combine(uploadDir, fileName);
                        file.SaveAs(filePath);
                        savedPaths.Add($"/Uploads/Trainees/{application.NationalIdNumber}/Receipts/{fileName}");
                    }
                }

                voucher.UploadedReceiptPath = string.Join(",", savedPaths);
                voucher.IsReceiptUploaded = true;
                voucher.Status = "بانتظار التدقيق المالي";

                if (application.ApplicationStatus.Name.Contains("بانتظار دفع"))
                {
                    var reviewStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "قيد المراجعة المبدئية" || s.Name == "قيد المراجعة");
                    if (reviewStatus != null) application.ApplicationStatusId = reviewStatus.Id;
                }

                db.SaveChanges();
                TempData["SuccessMessage"] = "تم رفع إيصال الدفع بنجاح، وهو الآن بانتظار التدقيق والاعتماد المالي.";
            }
            else
            {
                TempData["ErrorMessage"] = "يرجى اختيار ملف الإيصال أولاً.";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadModifiedResearch(int researchId, HttpPostedFileBase ResearchFile)
        {
            int userId = Convert.ToInt32(Session["UserId"]);
            var application = db.GraduateApplications.FirstOrDefault(a => a.UserId == userId);
            if (application == null) return RedirectToAction("LogOff", "Account");

            var research = db.LegalResearches.FirstOrDefault(r => r.Id == researchId && r.GraduateApplicationId == application.Id);
            if (research == null) return HttpNotFound();

            if (ResearchFile != null && ResearchFile.ContentLength > 0)
            {
                string uploadDir = Server.MapPath("~/Uploads/Trainees/" + application.NationalIdNumber + "/Research");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                string ext = Path.GetExtension(ResearchFile.FileName);
                string fileName = $"Research_Modified_{research.Id}_{Guid.NewGuid()}{ext}";
                string filePath = Path.Combine(uploadDir, fileName);
                ResearchFile.SaveAs(filePath);

                research.FinalDocumentPath = $"/Uploads/Trainees/{application.NationalIdNumber}/Research/{fileName}";
                research.Status = "تم تعيين لجنة";

                db.CommitteeDecisions.Add(new CommitteeDecision
                {
                    LegalResearchId = research.Id,
                    DecisionDate = DateTime.Now,
                    Result = "رفع تعديلات",
                    Notes = "قام المتدرب برفع النسخة المعدلة بناءً على ملاحظات اللجنة."
                });

                db.SaveChanges();
                TempData["SuccessMessage"] = "تم رفع النسخة المعدلة بنجاح. الملف الآن قيد المراجعة لدى اللجنة.";
            }
            else
            {
                TempData["ErrorMessage"] = "يرجى اختيار ملف البحث المراد رفعه.";
            }

            return RedirectToAction("Index");
        }


        // =========================================================
        // 💡 1. دالة عرض كشف الحساب المالي للمحامي (My Ledger)
        // =========================================================
        [HttpGet]
        public ActionResult MyLedger()
        {
            if (Session["UserId"] == null) return RedirectToAction("LogOff", "Account");
            int userId = Convert.ToInt32(Session["UserId"]);

            var application = db.GraduateApplications.FirstOrDefault(a => a.UserId == userId);
            if (application == null) return RedirectToAction("LogOff", "Account");

            // جلب الحركات المالية الخاصة بالمحامي
            var ledger = db.AdvocateLedgers
                           .Where(l => l.AdvocateId == application.Id)
                           .OrderBy(l => l.TransactionDate)
                           .ToList();

            decimal totalDebit = ledger.Sum(l => l.Debit);   // عليه
            decimal totalCredit = ledger.Sum(l => l.Credit); // له

            ViewBag.CurrentBalance = totalCredit - totalDebit;
            ViewBag.TotalDebit = totalDebit;
            ViewBag.TotalCredit = totalCredit;

            return View(ledger);
        }

        // =========================================================
        // 💡 2. دالة إصدار شهادة المزاولة مع الـ QR Code
        // =========================================================
        [HttpGet]
        public ActionResult MyCertificate()
        {
            if (Session["UserId"] == null) return RedirectToAction("LogOff", "Account");
            int userId = Convert.ToInt32(Session["UserId"]);

            var application = db.GraduateApplications
                                .Include(a => a.ApplicationStatus)
                                .FirstOrDefault(a => a.UserId == userId);

            if (application == null) return RedirectToAction("LogOff", "Account");

            // التحقق من أن المحامي مزاول فعلاً وليس موقوفاً
            if (application.ApplicationStatus?.Name != "محامي مزاول")
            {
                TempData["ErrorMessage"] = "عذراً، إصدار شهادة المزاولة متاح فقط للمحامين المزاولين حالياً.";
                return RedirectToAction("Index");
            }

            // فحص وجود ذمم مالية متأخرة (تمنع إصدار الشهادة)
            decimal totalDebit = db.AdvocateLedgers.Where(l => l.AdvocateId == application.Id).Select(l => l.Debit).DefaultIfEmpty(0).Sum();
            decimal totalCredit = db.AdvocateLedgers.Where(l => l.AdvocateId == application.Id).Select(l => l.Credit).DefaultIfEmpty(0).Sum();
            decimal balance = totalCredit - totalDebit;

            if (balance < 0)
            {
                TempData["ErrorMessage"] = $"عذراً، لا يمكن إصدار الشهادة. يوجد في ذمتك متأخرات مالية بقيمة {Math.Abs(balance)} ₪.";
                return RedirectToAction("Index");
            }

            // إنشاء رابط التحقق للـ QR Code (يوجه لرابط عام في النظام للتأكد من صحة الشهادة)
            // ملاحظة: سنستخدم API مجاني لتوليد الـ QR Code داخل الـ View لتسهيل الأمر برمجياً
            string verificationUrl = Url.Action("Verify", "Public", new { area = "", id = application.NationalIdNumber }, Request.Url.Scheme);
            ViewBag.VerificationUrl = verificationUrl;
            ViewBag.IssueDate = DateTime.Now;

            return View(application);
        }







        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}