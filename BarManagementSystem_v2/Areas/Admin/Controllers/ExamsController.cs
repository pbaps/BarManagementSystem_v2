using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Areas.Admin.ViewModels;
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using System.Collections.Generic;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.IO;
using BarManagementSystem_v2.Services;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class ExamsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==================================================================
        // 1. إدارة الامتحانات (القائمة، الإنشاء، التعديل)
        // ==================================================================
        public ActionResult Index(string searchString)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            // إلغاء تفعيل الامتحانات المنتهية تلقائيًا
            var examsToDeactivate = db.Exams.Where(e => e.IsActive && e.EndTime <= DateTime.Now).ToList();
            if (examsToDeactivate.Any())
            {
                foreach (var exam in examsToDeactivate) exam.IsActive = false;
                db.SaveChanges();
            }

            var examsQuery = db.Exams.Include(e => e.ExamType).Include(e => e.Enrollments).AsQueryable();

            if (!String.IsNullOrEmpty(searchString))
                examsQuery = examsQuery.Where(e => e.Title.Contains(searchString));

            var allExams = examsQuery.OrderByDescending(e => e.StartTime).ToList();

            var viewModel = new ExamIndexViewModel
            {
                ActiveExams = allExams.Where(e => e.IsActive && e.EndTime > DateTime.Now).ToList(),
                FinishedExams = allExams.Where(e => !e.IsActive || e.EndTime <= DateTime.Now).ToList(),
                SearchString = searchString
            };

            return View(viewModel);
        }

        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            ViewBag.ExamTypeId = new SelectList(db.ExamTypes, "Id", "Name");
            ViewBag.RequiredApplicationStatusId = new SelectList(db.ApplicationStatuses, "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Id,ExamTypeId,Title,StartTime,EndTime,DurationInMinutes,IsActive,ShowResultInstantly,PassingPercentage,MinPracticeYears,RequiredApplicationStatusId,RequirementsNote")] Exam exam)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                db.Exams.Add(exam);
                db.SaveChanges();
                AuditService.LogAction("Create Exam", "Exams", $"Created exam: {exam.Title}");
                TempData["SuccessMessage"] = "تم إنشاء الامتحان بنجاح.";
                return RedirectToAction("Index");
            }

            ViewBag.ExamTypeId = new SelectList(db.ExamTypes, "Id", "Name", exam.ExamTypeId);
            ViewBag.RequiredApplicationStatusId = new SelectList(db.ApplicationStatuses, "Id", "Name", exam.RequiredApplicationStatusId);
            return View(exam);
        }

        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            Exam exam = db.Exams.Find(id);
            if (exam == null) return HttpNotFound();

            ViewBag.ExamTypeId = new SelectList(db.ExamTypes, "Id", "Name", exam.ExamTypeId);
            ViewBag.RequiredApplicationStatusId = new SelectList(db.ApplicationStatuses, "Id", "Name", exam.RequiredApplicationStatusId);
            return View(exam);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,ExamTypeId,Title,StartTime,EndTime,DurationInMinutes,IsActive,ShowResultInstantly,PassingPercentage,MinPracticeYears,RequiredApplicationStatusId,RequirementsNote")] Exam exam)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                db.Entry(exam).State = EntityState.Modified;
                db.SaveChanges();
                AuditService.LogAction("Edit Exam", "Exams", $"Updated exam: {exam.Title}");
                TempData["SuccessMessage"] = "تم تعديل بيانات الامتحان بنجاح.";
                return RedirectToAction("Index");
            }
            ViewBag.ExamTypeId = new SelectList(db.ExamTypes, "Id", "Name", exam.ExamTypeId);
            ViewBag.RequiredApplicationStatusId = new SelectList(db.ApplicationStatuses, "Id", "Name", exam.RequiredApplicationStatusId);
            return View(exam);
        }

        // ==================================================================
        // 2. تصدير واستيراد النتائج (Excel)
        // ==================================================================
        public ActionResult UploadWrittenResults(int? examId)
        {
            if (!PermissionHelper.HasPermission("Exams_Results_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (examId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var exam = db.Exams.Include(e => e.ExamType).FirstOrDefault(e => e.Id == examId);
            if (exam == null) return HttpNotFound();

            var viewModel = new UploadExamResultsViewModel { ExamId = exam.Id, ExamTitle = exam.Title };
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadWrittenResults(UploadExamResultsViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Exams_Results_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (!ModelState.IsValid) return View(viewModel);
            if (viewModel.UploadedFile == null || viewModel.UploadedFile.ContentLength == 0)
            {
                ModelState.AddModelError("UploadedFile", "الرجاء اختيار ملف.");
                return View(viewModel);
            }

            var exam = db.Exams.Find(viewModel.ExamId);
            if (exam == null) return HttpNotFound();

            var allEnrollments = db.ExamEnrollments
                .Include(e => e.GraduateApplication)
                .Include(e => e.ExamApplication)
                .Where(e => e.ExamId == viewModel.ExamId).ToList();

            int updatedCount = 0;
            var errorList = new List<string>();

            try
            {
             //   ExcelPackage.LicenseContext = LicenseContext.NonCommercial; // ضروري لنسخ EPPlus الحديثة
                using (var package = new ExcelPackage(viewModel.UploadedFile.InputStream))
                {
                    var worksheet = package.Workbook.Worksheets.FirstOrDefault();
                    if (worksheet == null)
                    {
                        ModelState.AddModelError("", "ملف الإكسل فارغ.");
                        return View(viewModel);
                    }

                    for (int row = 2; row <= worksheet.Dimension.End.Row; row++)
                    {
                        var nationalId = worksheet.Cells[row, 1].GetValue<string>()?.Trim();
                        var resultText = worksheet.Cells[row, 3].GetValue<string>()?.Trim();
                        var scoreVal = worksheet.Cells[row, 4].GetValue<double?>();

                        if (string.IsNullOrWhiteSpace(nationalId)) continue;

                        var enrollment = allEnrollments.FirstOrDefault(e =>
                            (e.GraduateApplication != null && e.GraduateApplication.NationalIdNumber == nationalId) ||
                            (e.ExamApplication != null && e.ExamApplication.NationalIdNumber == nationalId)
                        );

                        if (enrollment == null)
                        {
                            errorList.Add($"السطر {row}: الرقم الوطني {nationalId} غير مسجل.");
                            continue;
                        }

                        enrollment.Result = resultText;
                        enrollment.Score = scoreVal;

                        if (enrollment.ExamApplication != null)
                        {
                            enrollment.ExamApplication.ExamScore = scoreVal;
                            enrollment.ExamApplication.ExamResult = resultText;
                            if (resultText == "ناجح") enrollment.ExamApplication.Status = "ناجح (بانتظار استكمال النواقص)";
                            else if (resultText == "راسب") enrollment.ExamApplication.Status = "راسب";
                        }
                        db.Entry(enrollment).State = EntityState.Modified;
                        updatedCount++;
                    }
                }

                if (updatedCount > 0)
                {
                    db.SaveChanges();
                    AuditService.LogAction("Upload Results", "Exams", $"Uploaded results for Exam {exam.Id}. Updated {updatedCount} records.");
                    TempData["SuccessMessage"] = $"تم تحديث نتائج {updatedCount} متقدم بنجاح.";
                }

                if (errorList.Any())
                {
                    string errorHtml = "<ul>" + string.Join("", errorList.Take(10).Select(e => $"<li>{e}</li>")) + "</ul>";
                    TempData["WarningMessage"] = "تمت العملية مع بعض الملاحظات:<br>" + errorHtml;
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "حدث خطأ أثناء قراءة الملف: " + ex.Message;
                return View(viewModel);
            }

            return RedirectToAction("ManageResults", "ExamEnrollments", new { examId = viewModel.ExamId });
        }

        public ActionResult ExportResults(int examId)
        {
            if (!PermissionHelper.HasPermission("CanExport")) return RedirectToAction("AccessDenied", "AdminLogin");

            var exam = db.Exams.Include(e => e.ExamType).FirstOrDefault(e => e.Id == examId);
            if (exam == null) return HttpNotFound();

            var enrollments = db.ExamEnrollments
                .Include(e => e.ExamApplication)
                .Include(e => e.GraduateApplication)
                .Where(e => e.ExamId == examId).ToList();

          ///  ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("النتائج");
                worksheet.View.RightToLeft = true;

                worksheet.Cells["A1"].Value = "الرقم الوطني";
                worksheet.Cells["B1"].Value = "الاسم";
                worksheet.Cells["C1"].Value = "النتيجة";
                worksheet.Cells["D1"].Value = "الدرجة";

                using (var range = worksheet.Cells["A1:D1"])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                int row = 2;
                foreach (var enrollment in enrollments)
                {
                    worksheet.Cells[row, 1].Value = enrollment.ExamApplication?.NationalIdNumber ?? enrollment.GraduateApplication?.NationalIdNumber;
                    worksheet.Cells[row, 2].Value = enrollment.ExamApplication?.FullName ?? enrollment.GraduateApplication?.ArabicName;
                    worksheet.Cells[row, 3].Value = enrollment.Result;
                    worksheet.Cells[row, 4].Value = enrollment.Score;
                    row++;
                }

                worksheet.Cells.AutoFitColumns();
                var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;
                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Results_{exam.Title}_{DateTime.Now:yyyyMMdd}.xlsx");
            }
        }

        public ActionResult DownloadWrittenExamTemplate()
        {
         ///   ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("نموذج إدخال النتائج");
                worksheet.View.RightToLeft = true;

                worksheet.Cells["A1"].Value = "الرقم الوطني (مطلوب)";
                worksheet.Cells["B1"].Value = "الاسم (للمرجع فقط)";
                worksheet.Cells["C1"].Value = "النتيجة (مطلوب: 'ناجح' أو 'راسب')";
                worksheet.Cells["D1"].Value = "الدرجة (اختياري - رقم فقط)";

                using (var range = worksheet.Cells["A1:D1"])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
                var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;
                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "WrittenExamResultsTemplate.xlsx");
            }
        }
 
        // ==================================================================
        // 3. تعيين المصححين (للامتحانات الإلكترونية المقالية)
        // ==================================================================
        [HttpGet]
        public ActionResult AssignGraders(int? id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var exam = db.Exams.Find(id);
            if (exam == null) return HttpNotFound();

            // جلب الأسئلة المقالية الخاصة بهذا الامتحان
            var essayQuestions = db.Questions
                .Include(q => q.QuestionType)
                .Where(q => q.ExamId == id && q.QuestionType.Name == "مقالي")
                .ToList();

            // 💡 الحل هنا: جلب جميع المستخدمين الفعالين مع تضمين جدول الصلاحيات
            var potentialGraders = db.Users
                .Include(u => u.UserType) // تضمين جدول أنواع المستخدمين
                .Where(u => u.IsActive)   // جلب الفعالين فقط
                .ToList()                 // تنفيذ الاستعلام أولاً
                .Select(u => new
                {
                    Id = u.Id,
                    // عرض اسم المستخدم وبجانبه نوع صلاحيته بين قوسين
                    Name = $"{u.FullName} ({(u.UserType?.NameArabic ?? u.UserType?.NameEnglish ?? "بدون صلاحية")})"
                })
                .ToList();

            // تجهيز قائمة المصححين للـ DropDownList
            ViewBag.Graders = new SelectList(potentialGraders, "Id", "Name");

            var viewModel = new AssignGraderViewModel
            {
                ExamId = exam.Id,
                ExamTitle = exam.Title,
                EssayQuestions = essayQuestions.Select(q => new EssayQuestionGraderAssignment
                {
                    QuestionId = q.Id,
                    QuestionText = q.Text,
                    Points = q.Points,
                    AssignedGraderId = q.AssignedGraderId
                }).ToList()
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignGraders(AssignGraderViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                int updatedCount = 0;
                foreach (var questionAssignment in viewModel.EssayQuestions)
                {
                    // جلب السؤال من قاعدة البيانات
                    var question = db.Questions.Find(questionAssignment.QuestionId);
                    if (question != null)
                    {
                        // تحديث المصحح المسؤول (حتى لو كان null أي إزالة المصحح)
                        question.AssignedGraderId = questionAssignment.AssignedGraderId;
                        db.Entry(question).State = EntityState.Modified;
                        updatedCount++;
                    }
                }

                if (updatedCount > 0)
                {
                    db.SaveChanges();
                    AuditService.LogAction("Assign Graders", "Exams", $"Assigned graders for Exam ID {viewModel.ExamId}. Updated {updatedCount} questions.");
                    TempData["SuccessMessage"] = "تم حفظ توزيع مهام التصحيح بنجاح.";
                }

                return RedirectToAction("Index");
            }

            // في حال وجود خطأ في الموديل، نعيد تعبئة القائمة
            var potentialGraders = db.Users
                .Where(u => u.IsActive && (u.UserType.NameEnglish == "Employee" || u.UserType.NameEnglish == "Administrator" || u.UserType.NameEnglish == "Grader"))
                .Select(u => new { Id = u.Id, Name = u.FullName })
                .ToList();
            ViewBag.Graders = new SelectList(potentialGraders, "Id", "Name");

            return View(viewModel);
        }
        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}