using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class BoardMembersController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // عرض قائمة الأعضاء
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var members = db.BoardMembers.OrderBy(b => b.DisplayOrder).ToList();
            return View(members);
        }

        // إنشاء عضو جديد (GET)
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            // تحديد الترتيب التلقائي كآخر عنصر
            int nextOrder = db.BoardMembers.Any() ? db.BoardMembers.Max(b => b.DisplayOrder) + 1 : 1;
            return View(new BoardMember { DisplayOrder = nextOrder, IsActive = true });
        }

        // إنشاء عضو جديد (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(BoardMember boardMember)
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                db.BoardMembers.Add(boardMember);
                db.SaveChanges();
                AuditService.LogAction("Add Board Member", "BoardMembers", $"Added new board member: {boardMember.Name}");
                TempData["SuccessMessage"] = "تم إضافة عضو المجلس بنجاح.";
                return RedirectToAction("Index");
            }
            return View(boardMember);
        }

        // تعديل عضو (GET)
        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var boardMember = db.BoardMembers.Find(id);
            if (boardMember == null) return HttpNotFound();

            return View(boardMember);
        }

        // تعديل عضو (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(BoardMember boardMember)
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                db.Entry(boardMember).State = EntityState.Modified;
                db.SaveChanges();
                AuditService.LogAction("Edit Board Member", "BoardMembers", $"Updated board member: {boardMember.Name}");
                TempData["SuccessMessage"] = "تم تحديث بيانات عضو المجلس.";
                return RedirectToAction("Index");
            }
            return View(boardMember);
        }

        // حذف عضو
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var boardMember = db.BoardMembers.Find(id);
            if (boardMember != null)
            {
                db.BoardMembers.Remove(boardMember);
                db.SaveChanges();
                TempData["SuccessMessage"] = "تم حذف عضو المجلس بنجاح.";
            }
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}