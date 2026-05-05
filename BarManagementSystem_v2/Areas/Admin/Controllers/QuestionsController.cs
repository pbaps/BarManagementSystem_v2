using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using OfficeOpenXml; // تأكد من وجود Using هذا
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class QuestionsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // عرض أسئلة امتحان معين
        public ActionResult Index(int? examId)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (examId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var exam = db.Exams.Include(e => e.Questions.Select(q => q.Answers)).FirstOrDefault(e => e.Id == examId);
            if (exam == null) return HttpNotFound();

            return View(exam);
        }

        // إنشاء سؤال جديد
        public ActionResult Create(int? examId)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var exam = db.Exams.Find(examId);
            if (exam == null) return HttpNotFound();

            var viewModel = new QuestionViewModel
            {
                ExamId = exam.Id,
                ExamTitle = exam.Title,
                QuestionTypes = new SelectList(db.QuestionTypes, "Id", "Name")
            };
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(QuestionViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                var questionType = db.QuestionTypes.Find(viewModel.QuestionTypeId)?.Name;

                var question = new Question
                {
                    ExamId = viewModel.ExamId,
                    QuestionTypeId = viewModel.QuestionTypeId,
                    Text = viewModel.QuestionText, // لاحظ: استخدمنا Text بدلاً من QuestionText حسب المودل الجديد
                    Points = viewModel.Points,
                    Answers = new List<Answer>()
                };

                if (questionType == "اختيار من متعدد")
                {
                    if (viewModel.CorrectAnswerIndex == null)
                    {
                        ModelState.AddModelError("", "يجب تحديد الإجابة الصحيحة.");
                    }
                    else
                    {
                        for (int i = 0; i < viewModel.Answers.Count; i++)
                        {
                            if (!string.IsNullOrWhiteSpace(viewModel.Answers[i].AnswerText))
                            {
                                question.Answers.Add(new Answer { AnswerText = viewModel.Answers[i].AnswerText, IsCorrect = (i == viewModel.CorrectAnswerIndex) });
                            }
                        }
                    }
                }
                else if (questionType == "صواب وخطأ") // تأكد من الاسم في قاعدة البيانات (صواب وخطأ أو صح / خطأ)
                {
                    question.Answers.Add(new Answer { AnswerText = "صح", IsCorrect = viewModel.TrueFalseAnswer });
                    question.Answers.Add(new Answer { AnswerText = "خطأ", IsCorrect = !viewModel.TrueFalseAnswer });
                }
                else if (questionType == "مقالي")
                {
                    // المقالي لا يحتاج إجابات محددة
                }

                if (ModelState.IsValid)
                {
                    db.Questions.Add(question);
                    db.SaveChanges();
                    AuditService.LogAction("Add Question", "Questions", $"Added question to Exam ID {viewModel.ExamId}");
                    TempData["SuccessMessage"] = "تم إضافة السؤال بنجاح.";
                    return RedirectToAction("Index", new { examId = viewModel.ExamId });
                }
            }

            viewModel.QuestionTypes = new SelectList(db.QuestionTypes, "Id", "Name", viewModel.QuestionTypeId);
            return View(viewModel);
        }

        // تحميل قالب الإكسل
        public ActionResult DownloadTemplate()
        {
           /// ExcelPackage.LicenseContext = LicenseContext.NonCommercial; // ضروري للنسخ الجديدة

            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("نموذج الأسئلة");
                worksheet.Cells["A1"].Value = "نوع السؤال (اختيار من متعدد / صواب وخطأ / مقالي)";
                worksheet.Cells["B1"].Value = "نص السؤال";
                worksheet.Cells["C1"].Value = "الدرجة";
                worksheet.Cells["D1"].Value = "الإجابة 1";
                worksheet.Cells["E1"].Value = "الإجابة 2";
                worksheet.Cells["F1"].Value = "الإجابة 3";
                worksheet.Cells["G1"].Value = "الإجابة 4";
                worksheet.Cells["H1"].Value = "رقم الإجابة الصحيحة (1-4) أو (صح/خطأ)";

                worksheet.Cells["A1:H1"].Style.Font.Bold = true;
                worksheet.Cells.AutoFitColumns();

                var stream = new System.IO.MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "QuestionTemplate.xlsx");
            }
        }

        // استيراد الأسئلة من إكسل
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Import(int examId, HttpPostedFileBase file)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (file == null || file.ContentLength == 0)
            {
                TempData["ErrorMessage"] = "الرجاء اختيار ملف.";
                return RedirectToAction("Index", new { examId });
            }

            try
            {
              ///  ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                using (var package = new ExcelPackage(file.InputStream))
                {
                    var worksheet = package.Workbook.Worksheets.First();
                    int rowCount = worksheet.Dimension.Rows;
                    var questionTypes = db.QuestionTypes.ToList();

                    for (int row = 2; row <= rowCount; row++)
                    {
                        string typeName = worksheet.Cells[row, 1].Text.Trim();
                        var qType = questionTypes.FirstOrDefault(t => t.Name == typeName);
                        if (qType == null) continue;

                        var question = new Question
                        {
                            ExamId = examId,
                            QuestionTypeId = qType.Id,
                            Text = worksheet.Cells[row, 2].Text,
                            Points = double.TryParse(worksheet.Cells[row, 3].Text, out double p) ? p : 1,
                            Answers = new List<Answer>()
                        };

                        if (typeName == "اختيار من متعدد")
                        {
                            int correctIdx = int.Parse(worksheet.Cells[row, 8].Text) - 1;
                            for (int i = 0; i < 4; i++)
                            {
                                string ansText = worksheet.Cells[row, 4 + i].Text;
                                if (!string.IsNullOrWhiteSpace(ansText))
                                    question.Answers.Add(new Answer { AnswerText = ansText, IsCorrect = (i == correctIdx) });
                            }
                        }
                        else if (typeName == "صواب وخطأ")
                        {
                            string correctAns = worksheet.Cells[row, 8].Text.Trim();
                            question.Answers.Add(new Answer { AnswerText = "صح", IsCorrect = (correctAns == "صح") });
                            question.Answers.Add(new Answer { AnswerText = "خطأ", IsCorrect = (correctAns == "خطأ") });
                        }

                        db.Questions.Add(question);
                    }
                    db.SaveChanges();
                    AuditService.LogAction("Import Questions", "Questions", $"Imported questions from Excel to Exam ID {examId}");
                    TempData["SuccessMessage"] = "تم استيراد الأسئلة بنجاح.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "خطأ في الملف: " + ex.Message;
            }

            return RedirectToAction("Index", new { examId });
        }

        // حذف سؤال
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var question = db.Questions.Include(q => q.Answers).FirstOrDefault(q => q.Id == id);
            if (question != null)
            {
                int eId = question.ExamId;
                db.Answers.RemoveRange(question.Answers);
                db.Questions.Remove(question);
                db.SaveChanges();
                AuditService.LogAction("Delete Question", "Questions", $"Deleted question ID {id} from Exam ID {eId}");
                TempData["SuccessMessage"] = "تم الحذف.";
                return RedirectToAction("Index", new { examId = eId });
            }
            return RedirectToAction("Index", "Exams"); // Fallback
        }
    }
}