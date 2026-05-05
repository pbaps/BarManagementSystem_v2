using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class DecisionFollowUpController : BaseController
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index(int? sessionId)
        {
            if (!PermissionHelper.HasPermission("Council_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            // 1. جلب القرارات التي تحتاج لتنفيذ (الموافق عليها أو المعدلة)
            var baseQuery = db.AgendaItems.Include(i => i.CouncilSession)
                .Where(i => i.CouncilDecisionType == "Approved" || i.CouncilDecisionType == "Modified");

            if (sessionId != null)
            {
                baseQuery = baseQuery.Where(i => i.CouncilSessionId == sessionId);
                ViewBag.SelectedSession = "جلسة رقم " + db.CouncilSessions.Find(sessionId)?.SessionNumber;
            }
            else
            {
                ViewBag.SelectedSession = "كل الجلسات";
            }

            // 2. فصل القرارات إلى قائمتين (معلقة / قيد التنفيذ)
            var pendingDecisions = baseQuery
                .Where(i => string.IsNullOrEmpty(i.AssignedForExecutionUserId) || i.ExecutionStatus.Contains("أعيد"))
                .OrderByDescending(i => i.CouncilSession.SessionDate).ToList();

            var assignedDecisions = baseQuery
                .Where(i => !string.IsNullOrEmpty(i.AssignedForExecutionUserId) && !i.ExecutionStatus.Contains("أعيد"))
                .OrderByDescending(i => i.CouncilSession.SessionDate).ToList();

            // 3. جلب قائمة الموظفين
            var employeesList = db.Users.Where(u => u.IsActive).OrderBy(u => u.FullName).ToList();

            var viewModel = new DecisionFollowUpViewModel
            {
                PendingDecisions = pendingDecisions,
                AssignedDecisions = assignedDecisions,
                EmployeesList = new SelectList(employeesList, "Username", "FullName"),
                EmployeeNameMap = employeesList.ToDictionary(emp => emp.Username, emp => emp.FullName)
            };

            return View(viewModel);
        }

        [HttpPost]
        public ActionResult AssignForExecution(int itemId, string employeeUsername)
        {
            if (!PermissionHelper.HasPermission("Council_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var item = db.AgendaItems.Find(itemId);
            if (item != null)
            {
                item.AssignedForExecutionUserId = employeeUsername;
                item.ExecutionStatus = "بانتظار التنفيذ";
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم تعيين القرار للموظف بنجاح.";
            }
            return RedirectToAction("Index", new { sessionId = item.CouncilSessionId });
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}