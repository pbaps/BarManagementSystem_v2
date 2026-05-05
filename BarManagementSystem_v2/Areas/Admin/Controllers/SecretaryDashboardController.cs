using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class SecretaryDashboardController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            // التحقق من الصلاحية (أمين السر يجب أن يمتلك صلاحية تعديل المجلس)
            if (!PermissionHelper.HasPermission("Council_Edit") && !PermissionHelper.HasPermission("System_Admin"))
            {
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });
            }

            var dashboardData = new SecretaryDashboardViewModel();

            // 1. صندوق الوارد (الطلبات المعلقة التي لم تدرج في جلسة بعد)
            dashboardData.PendingInboxCount = db.AgendaItems
                .Count(i => i.CouncilSessionId == null && i.CouncilDecisionType == "Pending");

            // 2. الجلسة المفتوحة الحالية (إن وجدت)
            dashboardData.ActiveSession = db.CouncilSessions
                .Where(s => !s.IsFinalized)
                .OrderByDescending(s => s.SessionDate)
                .FirstOrDefault();

            if (dashboardData.ActiveSession != null)
            {
                dashboardData.ActiveSessionItemsCount = db.AgendaItems
                    .Count(i => i.CouncilSessionId == dashboardData.ActiveSession.Id);
            }

            // 3. القرارات بانتظار التوجيه والتنفيذ
            dashboardData.PendingExecutionCount = db.AgendaItems
                .Count(i => (i.CouncilDecisionType == "Approved" || i.CouncilDecisionType == "Modified")
                         && i.ExecutionStatus.Contains("بانتظار"));

            // 4. أحدث 5 طلبات واردة لعرضها في جدول الوصول السريع
            dashboardData.RecentInboxItems = db.AgendaItems
                .Where(i => i.CouncilSessionId == null && i.CouncilDecisionType == "Pending")
                .OrderByDescending(i => i.Id)
                .Take(5)
                .ToList();

            return View(dashboardData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }

    // 💡 ViewModel مخصص للوحة أمين السر
    public class SecretaryDashboardViewModel
    {
        public int PendingInboxCount { get; set; }
        public CouncilSession ActiveSession { get; set; }
        public int ActiveSessionItemsCount { get; set; }
        public int PendingExecutionCount { get; set; }
        public List<AgendaItem> RecentInboxItems { get; set; }
    }
}