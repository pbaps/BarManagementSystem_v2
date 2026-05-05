using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class MyExecutionTasksController : BaseController
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            var currentUsername = User.Identity.Name;
            var tasks = db.AgendaItems.Include(i => i.CouncilSession)
                .Where(i => i.AssignedForExecutionUserId == currentUsername && i.ExecutionStatus == "بانتظار التنفيذ")
                .ToList();

            return View(tasks);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SubmitExecutionAction(int itemId, string executionNotes, string selectedAction)
        {
            var item = db.AgendaItems.Find(itemId);
            if (item == null) return HttpNotFound();

            var currentUsernameForLog = Session["FullName"]?.ToString() ?? User.Identity.Name;
            item.EmployeeExecutionNotes = executionNotes;

            switch (selectedAction)
            {
                case "Execute":
                    item.ExecutionStatus = "تم التنفيذ";
                    AuditService.LogAction("ExecuteDecision", "MyExecutionTasks", $"قام '{currentUsernameForLog}' بتنفيذ القرار {item.Id}");
                    break;
                case "ReturnToSecretary":
                    item.ExecutionStatus = "أعيد للسكرتير (للمراجعة)";
                    item.AssignedForExecutionUserId = null;
                    AuditService.LogAction("ReturnDecision", "MyExecutionTasks", $"أعاد '{currentUsernameForLog}' القرار {item.Id} للمراجعة.");
                    break;
            }

            db.SaveChanges();
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}