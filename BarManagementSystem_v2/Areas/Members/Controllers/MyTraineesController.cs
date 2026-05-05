using BarManagementSystem_v2.Models;
using System;
using System.Linq;
using System.Data.Entity;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Members.Controllers
{
    [Authorize]
    public class MyTraineesController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==================================================================
        // 1. عرض تفاصيل ملف المتدرب (للمشرف الحالي فقط)
        // ==================================================================
        public ActionResult Details(int id)
        {
            if (Session["UserId"] == null) return RedirectToAction("Login", "Account");
            int userId = Convert.ToInt32(Session["UserId"]);

            // جلب المحامي المزاول (المشرف)
            var lawyer = db.GraduateApplications.FirstOrDefault(a => a.UserId == userId);
            if (lawyer == null) return RedirectToAction("Login", "Account");

            // جلب المتدرب بشرط أن يكون المحامي الذي سجل الدخول هو المشرف الفعلي له حالياً
            var trainee = db.GraduateApplications
                .Include(t => t.ApplicationStatus)
                .Include(t => t.ContactInfo)
                .FirstOrDefault(t => t.Id == id && t.SupervisorId == lawyer.Id);

            if (trainee == null)
            {
                TempData["ErrorMessage"] = "عفواً، لا تملك صلاحية الوصول لملف هذا المتدرب أو أنه لم يعد مسجلاً على اسمك.";
                return RedirectToAction("Index", "Dashboard");
            }

            // --- إعداد إحصائيات المتدرب للمشرف ---

            // 1. الأبحاث القانونية
            ViewBag.Researches = db.LegalResearches
                .Include(r => r.Decisions)
                .Where(r => r.GraduateApplicationId == trainee.Id)
                .OrderByDescending(r => r.SubmissionDate)
                .ToList();

            // 2. الحضور (عدد الساعات)
            ViewBag.AttendedHours = db.TraineeAttendances
                .Where(a => a.TraineeId == trainee.Id && a.Status == "حاضر")
                .Sum(a => (double?)a.Session.CreditHours) ?? 0;

            // 3. الامتحانات التحريرية
            ViewBag.WrittenExams = db.ExamEnrollments
                .Include(e => e.Exam.ExamType)
                .Where(e => e.GraduateApplicationId == trainee.Id)
                .OrderByDescending(e => e.Exam.StartTime)
                .ToList();

            // 4. الاختبارات الشفوية
            ViewBag.OralExams = db.OralExamEnrollments
                .Include(o => o.OralExamCommittee)
                .Where(o => o.GraduateApplicationId == trainee.Id)
                .OrderByDescending(o => o.ExamDate)
                .ToList();

            return View(trainee);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}