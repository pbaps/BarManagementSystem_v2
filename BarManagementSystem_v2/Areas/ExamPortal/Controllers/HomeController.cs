using BarManagementSystem_v2.Areas.ExamPortal.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.ExamPortal.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // =========================================================
        // 1. دوال مساعدة
        // =========================================================
        protected void AlertError(string message)
        {
            TempData["ErrorMessage"] = message;
        }

        protected void AlertSuccess(string message)
        {
            TempData["SuccessMessage"] = message;
        }

        // =========================================================
        // 2. التحقق من جلسة الطالب (SSO & Security Check)
        // =========================================================
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            string actionName = filterContext.ActionDescriptor.ActionName;

            // السماح بمرور دوال الدخول وحفظ الإجابات بدون تحقق مسبق
            if (actionName == "Login" || actionName == "SaveAnswer")
            {
                base.OnActionExecuting(filterContext);
                return;
            }

            // إذا كان يمتلك جلسة امتحان مسبقة
            if (Session["CandidateId"] != null)
            {
                base.OnActionExecuting(filterContext);
                return;
            }

            // 💡 السحر هنا (SSO): الدخول المباشر للمسجلين في النظام الرئيسي
            if (Session["UserId"] != null)
            {
                int userId = Convert.ToInt32(Session["UserId"]);

                // جلب العضو سواء كان متدرب أو محامي مزاول
                var member = db.GraduateApplications.FirstOrDefault(g => g.UserId == userId);

                if (member != null)
                {
                    // تفعيل جلسة الامتحان آلياً بالاعتماد على جلسة البوابة الرئيسية
                    Session["CandidateId"] = member.Id;
                    Session["CandidateName"] = member.ArabicName;
                    Session["CandidateType"] = "Member";

                    base.OnActionExecuting(filterContext);
                    return;
                }
            }

            // إذا لم يكن لديه أي جلسة، يتم توجيهه لشاشة تسجيل الدخول الخاصة بالامتحان (للمتقدمين الجدد)
            filterContext.Result = RedirectToAction("Login", "Home", new { area = "ExamPortal" });
        }

        // =========================================================
        // 3. صفحة الدخول (للمتقدمين الجدد فقط)
        // =========================================================
        public ActionResult Login()
        {
            if (Session["CandidateId"] != null)
                return RedirectToAction("Dashboard");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(ExamLoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            string inputHash = PasswordHelper.HashPassword(model.Password);

            // مسار: البحث في (المتقدمين الجدد) 
            var applicant = db.ExamApplications.FirstOrDefault(a => a.NationalIdNumber == model.NationalId);
            if (applicant != null)
            {
                if (applicant.TemporaryPassword != inputHash)
                {
                    AlertError("كلمة المرور غير صحيحة.");
                    return View(model);
                }

                if (!applicant.IsAccountCreated || (applicant.Status != "مقبول للامتحان" && applicant.Status != "معفى من الامتحان"))
                {
                    AlertError("عفواً، لا يمكنك دخول الامتحان. يرجى التأكد من سداد رسوم الامتحان واعتمادها من الإدارة أولاً.");
                    return View(model);
                }

                Session["CandidateId"] = applicant.Id;
                Session["CandidateName"] = applicant.FullName;
                Session["CandidateType"] = "Applicant";
                return RedirectToAction("Dashboard");
            }

            AlertError("رقم الهوية غير مسجل للمتقدمين الجدد. إذا كنت محامياً أو متدرباً، يرجى الدخول من البوابة الرئيسية.");
            return View(model);
        }

        // =========================================================
        // 4. لوحة التحكم الداخلية (يمكن تجاوزها للمسجلين عبر البوابة)
        // =========================================================
        public ActionResult Dashboard()
        {
            int candidateId = (int)Session["CandidateId"];
            string type = Session["CandidateType"].ToString();

            var enrollments = db.ExamEnrollments
                .Include(e => e.Exam)
                .Where(e => (type == "Applicant" ? e.ExamApplicationId == candidateId : e.GraduateApplicationId == candidateId)
                            && e.Exam.IsActive
                            && e.Exam.EndTime > DateTime.Now)
                .ToList();

            return View(enrollments);
        }

        // =========================================================
        // 5. بدء الامتحان (TakeExam) - الدخول المباشر
        // =========================================================
        public ActionResult TakeExam(int enrollmentId)
        {
            int candidateId = Convert.ToInt32(Session["CandidateId"]);

            var enrollment = db.ExamEnrollments
                .Include(e => e.Exam)
                .Include(e => e.Exam.Questions.Select(q => q.Answers))
                .Include(e => e.ExamApplication)
                .Include(e => e.GraduateApplication)
                .FirstOrDefault(e => e.Id == enrollmentId);

            if (enrollment == null) return HttpNotFound();

            // 💡 حماية: التأكد من أن المستخدم يحاول الدخول لامتحانه هو فقط
            if (enrollment.GraduateApplicationId != candidateId && enrollment.ExamApplicationId != candidateId)
            {
                return View("Error", (object)"لا تملك صلاحية الدخول لهذا الامتحان.");
            }

            if (DateTime.Now < enrollment.Exam.StartTime)
                return View("Error", (object)"الامتحان لم يبدأ بعد.");

            // نعتمد على Score لمعرفة ما إذا كان قد سلم الامتحان 
            if (DateTime.Now > enrollment.Exam.EndTime || enrollment.Score != null || enrollment.IsCompleted)
                return View("Error", (object)"عذراً، لقد قمت بتسليم إجابات هذا الامتحان مسبقاً أو انتهى وقته.");

            var remainingTime = enrollment.Exam.EndTime - DateTime.Now;
            ViewBag.TimeRemainingSeconds = remainingTime.TotalSeconds;

            return View(enrollment);
        }

        // =========================================================
        // 6. حفظ الإجابة (AJAX Save)
        // =========================================================
        [HttpPost]
        public ActionResult SaveAnswer(int enrollmentId, int questionId, int? selectedAnswerId, string essayAnswer)
        {
            if (Session["CandidateId"] == null) return Json(new { success = false });

            var enrollment = db.ExamEnrollments.Include(e => e.Exam).FirstOrDefault(e => e.Id == enrollmentId);
            if (enrollment == null || DateTime.Now > enrollment.Exam.EndTime)
                return Json(new { success = false, message = "TimeOver" });

            // البحث أو الإنشاء
            var existingAnswer = db.TraineeAnswers
                .FirstOrDefault(a => a.ExamEnrollmentId == enrollmentId && a.QuestionId == questionId);

            if (existingAnswer == null)
            {
                existingAnswer = new TraineeAnswer
                {
                    ExamEnrollmentId = enrollmentId,
                    QuestionId = questionId
                };
                db.TraineeAnswers.Add(existingAnswer);
            }

            // التحديث
            existingAnswer.SelectedAnswerId = selectedAnswerId;
            existingAnswer.EssayAnswerText = essayAnswer;
            existingAnswer.IsGraded = false;

            db.SaveChanges();
            return Json(new { success = true });
        }

        // =========================================================
        // 7. إنهاء الامتحان (Finish)
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult FinishExam(int enrollmentId)
        {
            var enrollment = db.ExamEnrollments
                .Include(e => e.Exam)
                .Include(e => e.Exam.Questions)
                .Include(e => e.Exam.Questions.Select(q => q.Answers))
                .FirstOrDefault(e => e.Id == enrollmentId);

            if (enrollment == null) return HttpNotFound();

            if (enrollment.Score != null || enrollment.IsCompleted)
                return View("ExamCompleted");

            // 1. التصحيح التلقائي
            var studentAnswers = db.TraineeAnswers
                .Where(a => a.ExamEnrollmentId == enrollmentId)
                .ToList();

            foreach (var answer in studentAnswers)
            {
                var question = enrollment.Exam.Questions.FirstOrDefault(q => q.Id == answer.QuestionId);
                if (question == null) continue;

                if (question.QuestionType.Name != "مقالي")
                {
                    var correctAnswer = question.Answers.FirstOrDefault(a => a.IsCorrect);
                    if (correctAnswer != null && answer.SelectedAnswerId == correctAnswer.Id)
                    {
                        answer.Score = question.Points;
                    }
                    else
                    {
                        answer.Score = 0;
                    }
                    answer.IsGraded = true;
                }
                else
                {
                    answer.IsGraded = false; // يترك للمصحح
                }
            }

            // 2. تحديث المجموع الكلي والحالة
            double currentTotal = studentAnswers.Where(a => a.Score != null).Sum(a => a.Score.Value);
            enrollment.Score = currentTotal;
            enrollment.IsCompleted = true;
            enrollment.CompletedAt = DateTime.Now;

            db.SaveChanges();

            return View("ExamCompleted");
        }

        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}