using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Areas.Admin.ViewModels;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using System.Collections.Generic;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Services;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class CoordinatorInboxController : BaseController
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("Council_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var pendingItems = db.AgendaItems.Include(i => i.Attachments).Where(i => i.CouncilSessionId == null).OrderByDescending(i => i.Id).ToList();
            var openSessions = db.CouncilSessions.Where(s => !s.IsFinalized).OrderByDescending(s => s.SessionDate).ToList();

            var viewModel = new CoordinatorDashboardViewModel { PendingItems = pendingItems };
            var sessionList = openSessions.Select(s => new { Id = s.Id, Text = $"جلسة {s.SessionNumber} - {s.SessionDate.ToShortDateString()}" }).ToList();
            viewModel.OpenSessions = new SelectList(sessionList, "Id", "Text");

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignItemsToSession(CoordinatorDashboardViewModel model)
        {
            if (!PermissionHelper.HasPermission("Council_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (model.SelectedSessionId == 0 || model.SelectedItemIds == null || !model.SelectedItemIds.Any())
            {
                TempData["SweetError"] = "يجب اختيار جلسة وتحديد بند واحد على الأقل للنقل.";
                return RedirectToAction("Index");
            }

            var itemsToUpdate = db.AgendaItems.Where(i => model.SelectedItemIds.Contains(i.Id)).ToList();
            foreach (var item in itemsToUpdate)
            {
                item.CouncilSessionId = model.SelectedSessionId;
                item.CouncilDecisionType = "Pending";
                if (item.ExecutionStatus != null && (item.ExecutionStatus.Contains("مؤجل") || item.ExecutionStatus.Contains("دراسة")))
                    item.ExecutionStatus = "معاد للعرض - قيد المناقشة";
                else
                    item.ExecutionStatus = "مدرج في الجدول";
                db.Entry(item).State = EntityState.Modified;
            }

            db.SaveChanges();
            AuditService.LogAction("Assign Items", "CouncilSessions", $"Assigned {itemsToUpdate.Count} items to Session {model.SelectedSessionId}");
            TempData["SweetSuccess"] = $"تم ترحيل {itemsToUpdate.Count} بند بنجاح إلى الجلسة.";

            return RedirectToAction("Details", "CouncilSessions", new { id = model.SelectedSessionId });
        }

        [ChildActionOnly]
        [AllowAnonymous]
        public ActionResult PendingRequestsNotification()
        {
            try
            {
                int pendingCount = db.AgendaItems.Count(i => i.CouncilSessionId == null);
                return PartialView("_PendingRequestsNotification", pendingCount);
            }
            catch { return Content(""); }
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}