using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class AuditLogsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // عرض سجلات النظام
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("AuditLogs"))
            {
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });
            }

            // جلب آخر 100 سجل (لتحسين الأداء)
            var logs = db.AuditLogs
                         .Include(l => l.User)
                         .OrderByDescending(l => l.Timestamp)
                         .Take(100)
                         .ToList();

            return View(logs);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}