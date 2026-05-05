using BarManagementSystem_v2.Models;
using System;
using System.Linq;
using System.Data.Entity;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Members.Controllers
{
    [Authorize]
    public class MyExamsController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. عرض الامتحانات الوظيفية المتاحة وحالة طلبات المحامي
        public ActionResult Index()
        {
            if (Session["UserId"] == null) return RedirectToAction("LogOff", "Account");
            int userId = Convert.ToInt32(Session["UserId"]);

            var advocate = db.GraduateApplications.Include(a => a.ApplicationStatus)
                                                  .FirstOrDefault(a => a.UserId == userId);

            if (advocate == null || !advocate.ApplicationStatus.Name.Contains("مزاول"))
            {
                TempData["ErrorMessage"] = "هذه الشاشة مخصصة للمحامين المزاولين فقط.";
                return RedirectToAction("Index", "Dashboard");
            }

            // جلب الامتحانات الوظيفية النشطة
            var activeFunctionalExams = db.Exams.Include(e => e.ExamType)
                .Where(e => e.IsActive && e.EndTime > DateTime.Now && e.ExamType.Name == "اختبار وظيفي")
                .OrderBy(e => e.StartTime)
                .ToList();

            // جلب سجل تسجيل المحامي في هذه الامتحانات
            var myEnrollments = db.ExamEnrollments
                .Where(e => e.GraduateApplicationId == advocate.Id)
                .ToList();

            ViewBag.MyEnrollments = myEnrollments;
            ViewBag.AdvocateId = advocate.Id;

            return View(activeFunctionalExams);
        }

        // 2. دالة تقديم الطلب
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApplyForExam(int examId)
        {
            if (Session["UserId"] == null) return RedirectToAction("LogOff", "Account");
            int userId = Convert.ToInt32(Session["UserId"]);

            var advocate = db.GraduateApplications.FirstOrDefault(a => a.UserId == userId);
            if (advocate == null) return HttpNotFound();

            // التحقق من عدم التسجيل المسبق
            bool alreadyEnrolled = db.ExamEnrollments.Any(e => e.ExamId == examId && e.GraduateApplicationId == advocate.Id);
            if (alreadyEnrolled)
            {
                TempData["ErrorMessage"] = "لقد قمت بتقديم طلب لهذا الاختبار مسبقاً.";
                return RedirectToAction("Index");
            }

            // تسجيل المحامي مباشرة مع حالة (بانتظار موافقة الإدارة)
            var enrollment = new ExamEnrollment
            {
                ExamId = examId,
                GraduateApplicationId = advocate.Id,
                Result = "بانتظار الموافقة", // 💡 استغلال ذكي للحقل لإدارة الحالة
                IsCompleted = false
            };

            db.ExamEnrollments.Add(enrollment);
            db.SaveChanges();

            TempData["SuccessMessage"] = "تم تقديم طلبك للاختبار الوظيفي بنجاح، وهو الآن بانتظار موافقة الإدارة (معفى من الرسوم).";
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}