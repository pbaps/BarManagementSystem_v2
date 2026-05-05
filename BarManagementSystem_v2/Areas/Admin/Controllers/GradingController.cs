using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity; // ضروري للـ Include

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class GradingController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. القائمة الرئيسية (المهام)
        public ActionResult Index()
        {
            // التحقق من الصلاحية
            if (!PermissionHelper.HasPermission("Exams_Manage"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (Session["UserId"] == null) return RedirectToAction("Login", "AdminLogin");
            int currentUserId = Convert.ToInt32(Session["UserId"]);

            // ✅ الاستعلام لا يفحص وقت الامتحان، لذا التصحيح مفتوح دائماً
            var myQuestions = db.Questions
                .Where(q => q.AssignedGraderId == currentUserId)
                .Select(q => new
                {
                    Question = q,
                    TotalAnswers = db.TraineeAnswers.Count(a => a.QuestionId == q.Id && a.EssayAnswerText != null),
                    GradedAnswers = db.TraineeAnswers.Count(a => a.QuestionId == q.Id && a.IsGraded)
                })
                .ToList()
                .Select(x => new GradingTaskViewModel
                {
                    QuestionId = x.Question.Id,
                    ExamTitle = x.Question.Exam.Title,
                    QuestionText = x.Question.Text,
                    TotalPapers = x.TotalAnswers,
                    GradedCount = x.GradedAnswers,
                    PendingCount = x.TotalAnswers - x.GradedAnswers,
                    MaxPoints = x.Question.Points
                }).ToList();

            return View(myQuestions);
        }

        // 2. بدء التصحيح (فتح ورقة)
        public ActionResult GradeQuestion(int questionId)
        {
            if (Session["UserId"] == null) return RedirectToAction("Login", "AdminLogin");
            int currentUserId = Convert.ToInt32(Session["UserId"]);

            var question = db.Questions.FirstOrDefault(q => q.Id == questionId && q.AssignedGraderId == currentUserId);
            if (question == null)
            {
                AlertError("ليس لديك صلاحية لتصحيح هذا السؤال.");
                return RedirectToAction("Index");
            }

            // جلب أول إجابة غير مصححة
            var nextAnswer = db.TraineeAnswers
                .Where(a => a.QuestionId == questionId && !a.IsGraded && a.EssayAnswerText != null)
                .FirstOrDefault();

            if (nextAnswer == null)
            {
                AlertSuccess("أحسنت! تم الانتهاء من تصحيح جميع الأوراق لهذا السؤال.");
                return RedirectToAction("Index");
            }

            var model = new GradePaperViewModel
            {
                AnswerId = nextAnswer.Id,
                QuestionText = question.Text,
                StudentAnswer = nextAnswer.EssayAnswerText,
                MaxPoints = question.Points,
                RemainingCount = db.TraineeAnswers.Count(a => a.QuestionId == questionId && !a.IsGraded && a.EssayAnswerText != null) - 1
            };

            return View(model);
        }

        // 3. حفظ الدرجة
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveGrade(GradePaperViewModel model)
        {
            if (Session["UserId"] == null) return RedirectToAction("Login", "AdminLogin");
            int currentUserId = Convert.ToInt32(Session["UserId"]);

            var answer = db.TraineeAnswers.Include(a => a.Question).FirstOrDefault(a => a.Id == model.AnswerId);

            if (answer != null && answer.Question.AssignedGraderId != currentUserId)
            {
                return RedirectToAction("AccessDenied", "AdminLogin");
            }

            if (answer != null)
            {
                if (model.Score > answer.Question.Points)
                {
                    ModelState.AddModelError("Score", $"الدرجة لا يمكن أن تكون أكبر من {answer.Question.Points}");
                }

                if (ModelState.IsValid)
                {
                    answer.Score = model.Score;
                    answer.IsGraded = true;
                    db.SaveChanges();

                    AuditService.LogAction("تصحيح يدوي", "Grading", $"قام {Session["FullName"]} بتصحيح إجابة ID {answer.Id}");

                    // ✅ تحديث مجموع الطالب وحالة النجاح
                    UpdateStudentTotal(answer.ExamEnrollmentId);

                    return RedirectToAction("GradeQuestion", new { questionId = answer.QuestionId });
                }
            }

            return View("GradeQuestion", model);
        }

        // دالة مساعدة لتحديث المجموع النهائي للطالب
        private void UpdateStudentTotal(int enrollmentId)
        {
            var enroll = db.ExamEnrollments.Include(e => e.Exam).FirstOrDefault(e => e.Id == enrollmentId);
            if (enroll != null)
            {
                // جمع كل الدرجات (المقالي + الأتمتة)
                var totalScore = db.TraineeAnswers
                    .Where(a => a.ExamEnrollmentId == enrollmentId && a.Score != null)
                    .Sum(a => a.Score) ?? 0;

                enroll.Score = totalScore;

                // تحديث حالة النجاح/الرسوب فوراً
                var exam = enroll.Exam ?? db.Exams.Find(enroll.ExamId);
                double totalPoints = db.Questions.Where(q => q.ExamId == exam.Id).Sum(q => (double?)q.Points) ?? 0;

                if (totalPoints > 0)
                {
                    double percent = (totalScore / totalPoints) * 100;
                    // يتم الاعتبار ناجحاً إذا تجاوز النسبة، ولكن يمكن للمدير تغيير الحالة لاحقاً
                    enroll.Result = percent >= exam.PassingPercentage ? "ناجح" : "راسب";
                }

                db.SaveChanges();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}