using BarManagementSystem_v2.Models;
using System;
using System.Linq;
using System.Data.Entity;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Members.Controllers
{
    [Authorize]
    public class MyCommitteesController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        private int GetCurrentLawyerId()
        {
            if (Session["UserId"] == null) return 0;
            int userId = Convert.ToInt32(Session["UserId"]);
            var lawyer = db.GraduateApplications.FirstOrDefault(a => a.UserId == userId);
            return lawyer?.Id ?? 0;
        }

 
        // =========================================================
        // 1. إدارة اللجان النقابية العامة (الشكاوى والتأديب)
        // =========================================================
        public ActionResult GeneralCommittee(int id)
        {
            int lawyerId = GetCurrentLawyerId();
            if (lawyerId == 0) return RedirectToAction("Login", "Account", new { area = "Members" });

            // 💡 تصحيح الاستعلام: نكتفي بجلب الجداول المرتبطة مباشرة
            var committee = db.Committees
                .Include(c => c.Cases)
                .Include(c => c.Meetings)
                .Include(c => c.PanelMembers) // جلب سجلات العضوية فقط
                .FirstOrDefault(c => c.Id == id);

            if (committee == null) return HttpNotFound();

            // التحقق من الصلاحية
            if (!db.CommitteePanelMembers.Any(m => m.CommitteeId == id && m.LawyerId == lawyerId && m.IsActive))
            {
                TempData["ErrorMessage"] = "عفواً، لا تملك صلاحية الدخول لهذه اللجنة.";
                return RedirectToAction("Index", "Dashboard");
            }

            ViewBag.CommitteeName = committee.Name;

            // 💡 جلب أسماء الأعضاء بشكل منفصل لإرسالها للـ View إذا أردت عرضهم
            ViewBag.CommitteeMembersList = db.CommitteePanelMembers
                .Where(m => m.CommitteeId == id)
                .Select(m => new {
                    m.Role,
                    LawyerName = db.GraduateApplications.Where(l => l.Id == m.LawyerId).Select(l => l.ArabicName).FirstOrDefault()
                }).ToList();

            return View(committee);
        }
        // =========================================================
        // 2. إدارة لجان مناقشة الأبحاث
        // =========================================================
        public ActionResult ResearchCommittee(int id)
        {
            int lawyerId = GetCurrentLawyerId();
            if (lawyerId == 0) return RedirectToAction("Login", "Account", new { area = "" });

            var committee = db.DiscussionCommittees
                .Include(c => c.Researches.Select(r => r.Trainee))
                .Include(c => c.Members)
                .FirstOrDefault(c => c.Id == id);

            if (committee == null) return HttpNotFound();

            if (!db.CommitteeMembers.Any(m => m.DiscussionCommitteeId == id && m.MemberLawyerId == lawyerId))
            {
                TempData["ErrorMessage"] = "عفواً، لا تملك صلاحية الدخول لهذه اللجنة.";
                return RedirectToAction("Index", "Dashboard");
            }

            ViewBag.CommitteeName = committee.CommitteeName;
            return View(committee);
        }

        // =========================================================
        // 3. إدارة لجان الاختبار الشفوي
        // =========================================================
        public ActionResult OralCommittee(int id)
        {
            int lawyerId = GetCurrentLawyerId();
            if (lawyerId == 0) return RedirectToAction("Login", "Account", new { area = "" });

            var committee = db.OralExamCommittees
                .Include(c => c.Enrollments.Select(e => e.Trainee))
                .Include(c => c.Members)
                .FirstOrDefault(c => c.Id == id);

            if (committee == null) return HttpNotFound();

            if (!db.OralExamCommitteeMembers.Any(m => m.OralExamCommitteeId == id && m.MemberLawyerId == lawyerId))
            {
                TempData["ErrorMessage"] = "عفواً، لا تملك صلاحية الدخول لهذه اللجنة.";
                return RedirectToAction("Index", "Dashboard");
            }

            ViewBag.CommitteeName = committee.CommitteeName;
            return View(committee);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}