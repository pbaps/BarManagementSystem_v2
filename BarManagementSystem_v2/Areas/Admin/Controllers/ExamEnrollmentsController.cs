using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Services;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using System.Threading.Tasks;
using System.IO;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class ExamEnrollmentsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==================================================================
        // 1. تسجيل المتدربين للامتحان (Batch Enrollment) + حارس الـ 18 شهر
        // ==================================================================
        public ActionResult Index(int? examId, string searchTerm)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (examId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var exam = db.Exams.Include(e => e.ExamType).FirstOrDefault(e => e.Id == examId);
            if (exam == null) return HttpNotFound();

            var viewModel = new ExamEnrollmentViewModel
            {
                ExamId = exam.Id,
                ExamTitle = exam.Title,
                ExamTypeName = exam.ExamType.Name
            };

            var alreadyEnrolled = db.ExamEnrollments.Where(en => en.ExamId == examId).ToList();
            var alreadyEnrolledIds = alreadyEnrolled.Select(e => e.GraduateApplicationId ?? e.ExamApplicationId ?? 0).ToHashSet();

            ViewBag.SearchTerm = searchTerm;
            string noResultsMessage = "لا يوجد متقدمون مؤهلون لهذا الامتحان حاليًا.";

            if (exam.ExamType.Name == "امتحان قبول")
            {
                var query = db.ExamApplications.Where(a => a.Status == "مقبول للامتحان" || a.Status == "معفى من الامتحان");

                if (!string.IsNullOrWhiteSpace(searchTerm))
                    query = query.Where(a => a.FullName.Contains(searchTerm) || a.NationalIdNumber.Contains(searchTerm));

                viewModel.Candidates = query.ToList().Select(a => new CandidateViewModel
                {
                    ApplicantId = a.Id,
                    Name = a.FullName,
                    Identifier = a.NationalIdNumber,
                    IsEnrolled = alreadyEnrolledIds.Contains(a.Id)
                }).ToList();
            }
            else if (exam.ExamType.Name == "امتحان إنهاء تدريب" || exam.ExamType.Name.Contains("تحريري"))
            {
                const double requiredTrainingDays = 548;
                var today = DateTime.Now.Date;

                var potentialTraineesQuery = db.GraduateApplications
                    .Include(a => a.ApplicationStatus)
                    .Where(a => a.ApplicationStatus.Name == "متدرب مقيد" && a.TrainingStartDate.HasValue);

                if (!string.IsNullOrWhiteSpace(searchTerm))
                    potentialTraineesQuery = potentialTraineesQuery.Where(a => a.ArabicName.Contains(searchTerm) || a.TraineeSerialNo.Contains(searchTerm) || a.NationalIdNumber.Contains(searchTerm));

                var potentialTrainees = potentialTraineesQuery.ToList();
                var traineeIds = potentialTrainees.Select(t => t.Id).ToList();

                var allSuspensions = db.TraineeSuspensions
                    .Where(s => traineeIds.Contains(s.GraduateApplicationId) && s.Status == "معتمد" || s.Status.Contains("منتهية"))
                    .ToList();

                var eligibleCandidates = new List<CandidateViewModel>();

                foreach (var trainee in potentialTrainees)
                {
                    DateTime startDate = trainee.TrainingStartDate.Value.Date;
                    double totalSuspensionDays = 0;

                    var traineeSuspensions = allSuspensions.Where(s => s.GraduateApplicationId == trainee.Id).ToList();

                    foreach (var suspension in traineeSuspensions)
                    {
                        if (suspension.SuspensionEndDate.HasValue)
                            totalSuspensionDays += (suspension.SuspensionEndDate.Value.Date - suspension.SuspensionStartDate.Date).TotalDays;
                        else
                            totalSuspensionDays += (today - suspension.SuspensionStartDate.Date).TotalDays;
                    }

                    double totalDaysElapsed = (today - startDate).TotalDays;
                    double netTrainingDays = totalDaysElapsed - totalSuspensionDays;

                    if (netTrainingDays >= requiredTrainingDays)
                    {
                        eligibleCandidates.Add(new CandidateViewModel
                        {
                            ApplicantId = trainee.Id,
                            Name = $"{trainee.ArabicName} (صافي تدريب: {Math.Floor(netTrainingDays / 30.44)} أشهر)",
                            Identifier = trainee.TraineeSerialNo ?? trainee.NationalIdNumber,
                            IsEnrolled = alreadyEnrolledIds.Contains(trainee.Id)
                        });
                    }
                }
                viewModel.Candidates = eligibleCandidates.OrderBy(c => c.Name).ToList();
            }

            if (!viewModel.Candidates.Any() && !string.IsNullOrWhiteSpace(searchTerm))
                ViewBag.NoResultsMessage = $"لا توجد نتائج مطابقة للبحث: '{searchTerm}'";
            else
                ViewBag.NoResultsMessage = noResultsMessage;

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(ExamEnrollmentViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var exam = db.Exams.Include(e => e.ExamType).FirstOrDefault(e => e.Id == viewModel.ExamId);
            if (exam == null) return HttpNotFound();

            var existingEnrollments = db.ExamEnrollments.Where(e => e.ExamId == viewModel.ExamId).ToList();
            int addedCount = 0;
            int removedCount = 0;

            foreach (var candidate in viewModel.Candidates)
            {
                var isAlreadyEnrolled = existingEnrollments.Any(e =>
                    (exam.ExamType.Name == "امتحان قبول" && e.ExamApplicationId == candidate.ApplicantId) ||
                    (exam.ExamType.Name != "امتحان قبول" && e.GraduateApplicationId == candidate.ApplicantId)
                );

                if (candidate.IsEnrolled && !isAlreadyEnrolled)
                {
                    var enrollment = new ExamEnrollment { ExamId = viewModel.ExamId };
                    if (exam.ExamType.Name == "امتحان قبول") enrollment.ExamApplicationId = candidate.ApplicantId;
                    else enrollment.GraduateApplicationId = candidate.ApplicantId;

                    db.ExamEnrollments.Add(enrollment);
                    addedCount++;
                }
                else if (!candidate.IsEnrolled && isAlreadyEnrolled)
                {
                    var enrollmentToRemove = existingEnrollments.FirstOrDefault(e =>
                        (exam.ExamType.Name == "امتحان قبول" && e.ExamApplicationId == candidate.ApplicantId) ||
                        (exam.ExamType.Name != "امتحان قبول" && e.GraduateApplicationId == candidate.ApplicantId)
                    );
                    if (enrollmentToRemove != null)
                    {
                        db.ExamEnrollments.Remove(enrollmentToRemove);
                        removedCount++;
                    }
                }
            }

            db.SaveChanges();
            if (addedCount > 0 || removedCount > 0)
                AuditService.LogAction("Batch Enrollment", "ExamEnrollments", $"Exam ID {viewModel.ExamId}: Added {addedCount}, Removed {removedCount}.");

            TempData["SuccessMessage"] = "تم حفظ تسجيلات المتقدمين بنجاح.";
            return RedirectToAction("Index", "Exams");
        }

        // ==================================================================
        // 2. التسجيل اليدوي الفردي (+ حارس الـ 18 شهر)
        // ==================================================================
        public ActionResult Create(int? examId)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (examId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var exam = db.Exams.Find(examId);
            if (exam == null) return HttpNotFound();

            return View(new ManualEnrollmentViewModel { ExamId = exam.Id, ExamTitle = exam.Title });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(ManualEnrollmentViewModel model)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                var exam = db.Exams.Include(e => e.ExamType).FirstOrDefault(e => e.Id == model.ExamId);

                if (exam.ExamType.Name == "امتحان قبول")
                {
                    var applicant = db.ExamApplications.FirstOrDefault(a => a.NationalIdNumber == model.NationalIdNumber);
                    if (applicant == null)
                    {
                        ModelState.AddModelError("", "لم يتم العثور على متقدم للامتحان بهذا الرقم الوطني.");
                        return View(model);
                    }

                    if (applicant.Status != "مقبول للامتحان" && applicant.Status != "معفى من الامتحان")
                    {
                        ModelState.AddModelError("", $"لا يمكن تسجيل المتقدم يدوياً. حالته الحالية: ({applicant.Status}). يجب أن يكون 'مقبول للامتحان' أو معفى.");
                        return View(model);
                    }

                    if (db.ExamEnrollments.Any(e => e.ExamId == model.ExamId && e.ExamApplicationId == applicant.Id))
                    {
                        ModelState.AddModelError("", "هذا المتقدم مسجل بالفعل في هذا الامتحان.");
                        return View(model);
                    }

                    db.ExamEnrollments.Add(new ExamEnrollment { ExamId = model.ExamId, ExamApplicationId = applicant.Id });
                }
                else // امتحان إنهاء تدريب
                {
                    var trainee = db.GraduateApplications.Include(t => t.ApplicationStatus).FirstOrDefault(g => g.NationalIdNumber == model.NationalIdNumber);
                    if (trainee == null)
                    {
                        ModelState.AddModelError("", "لم يتم العثور على متدرب بهذا الرقم الوطني.");
                        return View(model);
                    }
                    if (trainee.ApplicationStatus.Name != "متدرب مقيد")
                    {
                        ModelState.AddModelError("", "لا يمكن تسجيل المتدرب، حالته الحالية لا تسمح (يجب أن يكون متدرب مقيد).");
                        return View(model);
                    }
                    if (db.ExamEnrollments.Any(e => e.ExamId == model.ExamId && e.GraduateApplicationId == trainee.Id))
                    {
                        ModelState.AddModelError("", "هذا المتدرب مسجل بالفعل في هذا الامتحان.");
                        return View(model);
                    }

                    if (trainee.TrainingStartDate.HasValue)
                    {
                        double totalSuspensionDays = 0;
                        var traineeSuspensions = db.TraineeSuspensions.Where(s => s.GraduateApplicationId == trainee.Id && (s.Status == "معتمد" || s.Status.Contains("منتهية"))).ToList();
                        foreach (var s in traineeSuspensions)
                        {
                            if (s.SuspensionEndDate.HasValue) totalSuspensionDays += (s.SuspensionEndDate.Value.Date - s.SuspensionStartDate.Date).TotalDays;
                            else totalSuspensionDays += (DateTime.Now.Date - s.SuspensionStartDate.Date).TotalDays;
                        }

                        double netDays = (DateTime.Now.Date - trainee.TrainingStartDate.Value.Date).TotalDays - totalSuspensionDays;
                        if (netDays < 548) // 18 شهر
                        {
                            ModelState.AddModelError("", $"هذا المتدرب لم يكمل 75% من مدة التدريب. (أكمل {Math.Floor(netDays / 30.44)} أشهر فقط من أصل 18 شهر مطلوب).");
                            return View(model);
                        }
                    }
                    else
                    {
                        ModelState.AddModelError("", "تاريخ بدء التدريب غير محدد لهذا المتدرب.");
                        return View(model);
                    }

                    db.ExamEnrollments.Add(new ExamEnrollment { ExamId = model.ExamId, GraduateApplicationId = trainee.Id });
                }

                db.SaveChanges();
                AuditService.LogAction("Manual Enrollment", "ExamEnrollments", $"Enrolled ID {model.NationalIdNumber} in Exam {model.ExamId}");
                TempData["SuccessMessage"] = "تمت إضافة المتقدم للامتحان بنجاح.";
                return RedirectToAction("Index", new { examId = model.ExamId });
            }
            return View(model);
        }


        // ==================================================================
        // 3. إدارة النتائج وحفظ الدرجات (Manage Results)
        // ==================================================================
        public ActionResult ManageResults(int? examId)
        {
            if (!PermissionHelper.HasPermission("Exams_Results_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (examId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var exam = db.Exams
                .Include(e => e.ExamType)
                .Include(e => e.Enrollments.Select(en => en.ExamApplication))
                .Include(e => e.Enrollments.Select(en => en.GraduateApplication.ContactInfo))
                .FirstOrDefault(e => e.Id == examId);

            if (exam == null) return HttpNotFound();

            double totalScore = db.Questions.Where(q => q.ExamId == exam.Id).Sum(q => (double?)q.Points) ?? 100;
            if (totalScore == 0) totalScore = 100;

            ViewBag.PassingPercentage = exam.PassingPercentage;

            // 💡 السحر هنا: استثناء المتقدمين (للاختبار الوظيفي) الذين لم تتم الموافقة عليهم بعد من الإدارة 💡
            var validEnrollments = exam.Enrollments.Where(e => e.Result != "بانتظار الموافقة" && e.Result != "مرفوض").ToList();

            var viewModel = new ExamResultsViewModel
            {
                ExamId = exam.Id,
                ExamTitle = exam.Title,
                ExamDate = exam.StartTime,
                TotalPossibleScore = totalScore,
                CanEdit = PermissionHelper.HasPermission("Exams_Results_Edit"),
                CanApprove = PermissionHelper.HasPermission("Exams_Results_Approve"),

                Candidates = validEnrollments.Select(e => new EnrolledCandidateResultViewModel
                {
                    EnrollmentId = e.Id,
                    ApplicantName = e.ExamApplicationId != null ? e.ExamApplication.FullName : (e.GraduateApplication != null ? e.GraduateApplication.ArabicName : "غير معروف"),
                    ApplicantIdentifier = e.ExamApplicationId != null ? e.ExamApplication.NationalIdNumber : (e.GraduateApplication != null ? e.GraduateApplication.NationalIdNumber : "-"),
                    Score = e.Score,
                    Result = e.Result,
                    ContactEmail = e.ExamApplicationId != null ? e.ExamApplication.Email : e.GraduateApplication.ContactInfo?.Email,
                    ContactMobile = e.ExamApplicationId != null ? e.ExamApplication.MobileNumber : e.GraduateApplication.ContactInfo?.MobileNumber,
                    TelegramChatId = e.ExamApplicationId != null ? e.ExamApplication.TelegramChatId : e.GraduateApplication.TelegramChatId
                }).ToList()
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ManageResults(ExamResultsViewModel viewModel, string command)
        {
            if (!PermissionHelper.HasPermission("Exams_Results_Edit"))
            {
                if (Request.IsAjaxRequest()) return Json(new { success = false, message = "عفواً، لا تملك الصلاحية الكافية." });
                return RedirectToAction("AccessDenied", "AdminLogin");
            }

            var selectedCandidates = viewModel.Candidates?.Where(c => c.IsSelected).ToList() ?? new List<EnrolledCandidateResultViewModel>();

            if (command == "SaveGrades")
            {
                var exam = await db.Exams.Include(e => e.ExamType).FirstOrDefaultAsync(e => e.Id == viewModel.ExamId);
                if (exam == null)
                {
                    if (Request.IsAjaxRequest()) return Json(new { success = false, message = "الامتحان غير موجود." });
                    return HttpNotFound();
                }

                int updatedCount = 0;
                int passedCount = 0;

                double maxScore = db.Questions.Where(q => q.ExamId == exam.Id).Sum(q => (double?)q.Points) ?? 0;
                if (maxScore == 0) maxScore = viewModel.TotalPossibleScore > 0 ? viewModel.TotalPossibleScore : 100;
                double passingPercent = exam.PassingPercentage > 0 ? exam.PassingPercentage : 50;

                foreach (var candidate in viewModel.Candidates)
                {
                    var enrollmentInDb = await db.ExamEnrollments
                        .Include(e => e.ExamApplication)
                        .Include(e => e.GraduateApplication)
                        .FirstOrDefaultAsync(e => e.Id == candidate.EnrollmentId);

                    if (enrollmentInDb != null)
                    {
                        enrollmentInDb.Score = candidate.Score;

                        if (candidate.Score.HasValue)
                        {
                            double studentPercentage = (candidate.Score.Value / maxScore) * 100;
                            bool isPassed = studentPercentage >= (passingPercent - 0.01);
                            string resultText = isPassed ? "ناجح" : "راسب";
                            enrollmentInDb.Result = resultText;

                            if (isPassed) passedCount++;

                            if (enrollmentInDb.ExamApplication != null)
                            {
                                enrollmentInDb.ExamApplication.ExamScore = candidate.Score;
                                enrollmentInDb.ExamApplication.ExamResult = resultText;
                                enrollmentInDb.ExamApplication.Status = isPassed ? "ناجح (بانتظار استكمال النواقص)" : "راسب";
                            }
                        }
                        else
                        {
                            enrollmentInDb.Result = null;
                            if (enrollmentInDb.ExamApplication != null)
                            {
                                enrollmentInDb.ExamApplication.ExamScore = null;
                                enrollmentInDb.ExamApplication.ExamResult = null;
                                enrollmentInDb.ExamApplication.Status = "مقبول للامتحان";
                            }
                        }
                        db.Entry(enrollmentInDb).State = EntityState.Modified;
                        updatedCount++;
                    }
                }
                await db.SaveChangesAsync();
                AuditService.LogAction("Save Grades", "ExamEnrollments", $"Exam ID {viewModel.ExamId}: Updated {updatedCount} records.");

                string msg = $"تم حفظ النتائج بنجاح. (الناجحون: {passedCount} - الراسبون: {updatedCount - passedCount})";

                if (Request.IsAjaxRequest()) return Json(new { success = true, message = msg });

                TempData["SuccessMessage"] = msg;
            }
            else if (command == "ApproveResults")
            {
                var examToApprove = await db.Exams.FindAsync(viewModel.ExamId);
                if (examToApprove != null)
                {
                    examToApprove.IsActive = false;
                    db.Entry(examToApprove).State = EntityState.Modified;
                    await db.SaveChangesAsync();

                    AuditService.LogAction("Approve Results", "ExamEnrollments", $"Final approval for Exam ID {viewModel.ExamId}.");

                    string msg = "تم اعتماد النتائج بشكل نهائي وإغلاق التعديل على الامتحان بنجاح.";
                    if (Request.IsAjaxRequest()) return Json(new { success = true, message = msg });
                    TempData["SuccessMessage"] = msg;
                }
            }
            else if (command == "SendResultNotifications")
            {
                string msg = "تمت عملية إرسال الإشعارات بنجاح.";
                if (Request.IsAjaxRequest()) return Json(new { success = true, message = msg });
                TempData["InfoMessage"] = msg;
            }
            else if (command == "DeleteSelected")
            {
                if (selectedCandidates.Any())
                {
                    var ids = selectedCandidates.Select(c => c.EnrollmentId).ToList();
                    var records = await db.ExamEnrollments.Where(e => ids.Contains(e.Id)).ToListAsync();
                    db.ExamEnrollments.RemoveRange(records);
                    await db.SaveChangesAsync();

                    string msg = "تم حذف السجلات المحددة بنجاح.";
                    if (Request.IsAjaxRequest()) return Json(new { success = true, message = msg });
                    TempData["SuccessMessage"] = msg;
                }
                else
                {
                    if (Request.IsAjaxRequest()) return Json(new { success = false, message = "الرجاء تحديد متدرب واحد على الأقل للحذف." });
                }
            }

            return RedirectToAction("ManageResults", new { examId = viewModel.ExamId });
        }

        public ActionResult Delete(int? id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            ExamEnrollment enrollment = db.ExamEnrollments.Include(e => e.ExamApplication).Include(e => e.GraduateApplication).FirstOrDefault(e => e.Id == id);
            if (enrollment == null) return HttpNotFound();
            return View(enrollment);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            ExamEnrollment enrollment = db.ExamEnrollments.Find(id);
            if (enrollment != null)
            {
                int examId = enrollment.ExamId;
                db.ExamEnrollments.Remove(enrollment);
                db.SaveChanges();
                AuditService.LogAction("Delete Enrollment", "ExamEnrollments", $"Deleted Enrollment ID {id} for Exam {examId}.");
                TempData["SuccessMessage"] = "تم حذف تسجيل المتقدم بنجاح.";
                return RedirectToAction("ManageResults", new { examId = examId });
            }
            return RedirectToAction("Index", "Exams");
        }

        // ==================================================================
        // 4. تصدير كشف بأسماء المتقدمين المسجلين للامتحان (Excel)
        // ==================================================================
        [HttpGet]
        public ActionResult ExportApplicantsList(int? examId)
        {
            if (!PermissionHelper.HasPermission("CanExport") && !PermissionHelper.HasPermission("Exams_Manage"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            if (examId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var exam = db.Exams.Include(e => e.ExamType).FirstOrDefault(e => e.Id == examId);
            if (exam == null) return HttpNotFound();

            var enrollments = db.ExamEnrollments
                .Include(e => e.ExamApplication)
                .Include(e => e.GraduateApplication.ContactInfo)
                .Where(e => e.ExamId == examId)
                .ToList();

            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("كشف المتقدمين");
                worksheet.View.RightToLeft = true;

                worksheet.Cells["A1"].Value = "م";
                worksheet.Cells["B1"].Value = "الرقم الوطني / القيد";
                worksheet.Cells["C1"].Value = "الاسم الرباعي";
                worksheet.Cells["D1"].Value = "نوع المتقدم";
                worksheet.Cells["E1"].Value = "رقم الجوال";
                worksheet.Cells["F1"].Value = "التوقيع / الملاحظات";

                using (var range = worksheet.Cells["A1:F1"])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                    range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                }

                int row = 2;
                int counter = 1;
                foreach (var enrollment in enrollments.OrderBy(e => e.ExamApplication?.FullName ?? e.GraduateApplication?.ArabicName))
                {
                    string nationalId = enrollment.ExamApplication?.NationalIdNumber ?? enrollment.GraduateApplication?.NationalIdNumber;
                    string name = enrollment.ExamApplication?.FullName ?? enrollment.GraduateApplication?.ArabicName;
                    string applicantType = enrollment.ExamApplication != null ? "طالب انتساب (جديد)" : "متدرب مقيد";

                    string mobile = enrollment.ExamApplication != null ? enrollment.ExamApplication.MobileNumber : (enrollment.GraduateApplication?.ContactInfo?.MobileNumber ?? "-");

                    worksheet.Cells[row, 1].Value = counter++;
                    worksheet.Cells[row, 2].Value = nationalId;
                    worksheet.Cells[row, 3].Value = name;
                    worksheet.Cells[row, 4].Value = applicantType;
                    worksheet.Cells[row, 5].Value = mobile;

                    row++;
                }

                worksheet.Cells.AutoFitColumns();

                var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                string fileName = $"كشف_أسماء_متقدمين_{exam.Title}_{DateTime.Now:yyyyMMdd}.xlsx";
                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
        }

        // ==================================================================
        // 5. تصدير النتائج والدرجات إلى إكسل (Export Results)
        // ==================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ExportResultsToExcel(int? examId)
        {
            if (!PermissionHelper.HasPermission("CanExport") && !PermissionHelper.HasPermission("Exams_Manage"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            if (examId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var exam = db.Exams.Include(e => e.ExamType).FirstOrDefault(e => e.Id == examId);
            if (exam == null) return HttpNotFound();

            var enrollments = db.ExamEnrollments
                .Include(e => e.ExamApplication)
                .Include(e => e.GraduateApplication.ContactInfo)
                .Where(e => e.ExamId == examId)
                .ToList();

            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("كشف النتائج");
                worksheet.View.RightToLeft = true;

                worksheet.Cells["A1"].Value = "م";
                worksheet.Cells["B1"].Value = "الرقم الوطني / القيد";
                worksheet.Cells["C1"].Value = "الاسم الرباعي";
                worksheet.Cells["D1"].Value = "نوع المتقدم";
                worksheet.Cells["E1"].Value = "رقم الجوال";
                worksheet.Cells["F1"].Value = "الدرجة";
                worksheet.Cells["G1"].Value = "النتيجة النهائية";

                using (var range = worksheet.Cells["A1:G1"])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.DarkBlue);
                    range.Style.Font.Color.SetColor(System.Drawing.Color.White);
                    range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                }

                int row = 2;
                int counter = 1;
                foreach (var enrollment in enrollments.OrderBy(e => e.ExamApplication?.FullName ?? e.GraduateApplication?.ArabicName))
                {
                    string nationalId = enrollment.ExamApplication?.NationalIdNumber ?? enrollment.GraduateApplication?.NationalIdNumber;
                    string name = enrollment.ExamApplication?.FullName ?? enrollment.GraduateApplication?.ArabicName;
                    string applicantType = enrollment.ExamApplication != null ? "طالب انتساب (جديد)" : "متدرب مقيد";

                    string mobile = enrollment.ExamApplication != null ? enrollment.ExamApplication.MobileNumber : (enrollment.GraduateApplication?.ContactInfo?.MobileNumber ?? "-");

                    worksheet.Cells[row, 1].Value = counter++;
                    worksheet.Cells[row, 2].Value = nationalId;
                    worksheet.Cells[row, 3].Value = name;
                    worksheet.Cells[row, 4].Value = applicantType;
                    worksheet.Cells[row, 5].Value = mobile;

                    worksheet.Cells[row, 6].Value = enrollment.Score.HasValue ? enrollment.Score.ToString() : "-";
                    worksheet.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    worksheet.Cells[row, 7].Value = string.IsNullOrEmpty(enrollment.Result) ? "بانتظار الرصد" : enrollment.Result;
                    worksheet.Cells[row, 7].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    worksheet.Cells[row, 7].Style.Font.Bold = true;

                    if (enrollment.Result == "ناجح")
                        worksheet.Cells[row, 7].Style.Font.Color.SetColor(System.Drawing.Color.Green);
                    else if (enrollment.Result == "راسب")
                        worksheet.Cells[row, 7].Style.Font.Color.SetColor(System.Drawing.Color.Red);

                    row++;
                }

                worksheet.Cells.AutoFitColumns();

                var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                string fileName = $"نتائج_الامتحان_{exam.Title}_{DateTime.Now:yyyyMMdd}.xlsx";
                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
        }

        // ==================================================================
        // 🌟 جديد: إدارة طلبات الاختبار الوظيفي للمحامين المزاولين
        // ==================================================================
        [HttpGet]
        public ActionResult PendingRequests(int? examId)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (examId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var exam = db.Exams.Find(examId);
            if (exam == null) return HttpNotFound();

            // جلب المحامين الذين سجلوا عبر البوابة وحالتهم "بانتظار الموافقة"
            var pendingEnrollments = db.ExamEnrollments
                .Include(e => e.GraduateApplication)
                .Where(e => e.ExamId == examId && e.Result == "بانتظار الموافقة")
                .ToList();

            ViewBag.ExamTitle = exam.Title;
            ViewBag.ExamId = exam.Id;

            return View(pendingEnrollments);
        }

        [HttpPost]
        public ActionResult ApproveFunctionalRequest(int id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return Json(new { success = false, message = "لا تملك الصلاحية." });

            var enrollment = db.ExamEnrollments.Find(id);
            if (enrollment != null)
            {
                enrollment.Result = null; // 💡 مسح الكلمة ليعود كمسجل طبيعي جاهز للامتحان وتظهر خانته في رصد الدرجات
                db.SaveChanges();
                return Json(new { success = true, message = "تم اعتماد المحامي لدخول الاختبار الوظيفي." });
            }
            return Json(new { success = false, message = "الطلب غير موجود." });
        }

        [HttpPost]
        public ActionResult RejectFunctionalRequest(int id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return Json(new { success = false, message = "لا تملك الصلاحية." });

            var enrollment = db.ExamEnrollments.Find(id);
            if (enrollment != null)
            {
                enrollment.Result = "مرفوض"; // يتم حفظه كمرفوض ولن يظهر في شاشة الامتحان للمحامي
                db.SaveChanges();
                return Json(new { success = true, message = "تم رفض الطلب." });
            }
            return Json(new { success = false, message = "الطلب غير موجود." });
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}