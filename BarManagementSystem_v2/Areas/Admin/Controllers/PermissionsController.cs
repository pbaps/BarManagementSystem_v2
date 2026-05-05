using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    public class PermissionsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. عرض قائمة أنواع المستخدمين (الأدوار) لاختيار واحد لتعديله
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("ManagePermissions"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var roles = db.UserTypes.ToList();
            return View(roles);
        }

        // 2. عرض شاشة التعديل (GET) - لعرض الصلاحيات فقط
        [HttpGet]
        public ActionResult Manage(int id)
        {
            if (!PermissionHelper.HasPermission("ManagePermissions"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var userType = db.UserTypes.Find(id);
            if (userType == null) return HttpNotFound();

            var allPermissions = db.Permissions.OrderBy(p => p.Module).ThenBy(p => p.Name).ToList();

            var currentPermissions = db.UserTypePermissions
                                       .Where(p => p.UserTypeId == id)
                                       .Select(p => p.PermissionId)
                                       .ToList();

            var model = new RolePermissionsViewModel
            {
                UserTypeId = userType.Id,
                UserTypeName = userType.NameArabic,
                Permissions = allPermissions.Select(p => new PermissionEditorItem
                {
                    PermissionId = p.Id,
                    PermissionName = p.Name,
                    PermissionDescription = p.Description ?? p.Name,
                    Module = p.Module ?? "عام",
                    IsSelected = currentPermissions.Contains(p.Id)
                }).ToList()
            };

            return View(model);
        }

        // 3. حفظ التغييرات (POST) - لتخزين الصلاحيات الجديدة في قاعدة البيانات
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Manage(RolePermissionsViewModel model)
        {
            if (!PermissionHelper.HasPermission("ManagePermissions"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            // حذف الصلاحيات القديمة لهذا الدور
            var existingPermissions = db.UserTypePermissions.Where(p => p.UserTypeId == model.UserTypeId);
            db.UserTypePermissions.RemoveRange(existingPermissions);

            // إضافة الصلاحيات الجديدة المختارة
            var selectedPermissions = model.Permissions.Where(p => p.IsSelected).ToList();

            foreach (var perm in selectedPermissions)
            {
                db.UserTypePermissions.Add(new UserTypePermission
                {
                    UserTypeId = model.UserTypeId,
                    PermissionId = perm.PermissionId
                });
            }

            db.SaveChanges();

            // 💡 السطر الأهم: مسح الذاكرة المؤقتة ليتم إجبار النظام على قراءة الصلاحيات الجديدة 💡
            PermissionHelper.ClearPermissionsCache();

            AuditService.LogAction("تعديل صلاحيات", "Permissions", $"تم تحديث صلاحيات الدور: {model.UserTypeName}");
            TempData["SuccessMessage"] = "تم تحديث الصلاحيات بنجاح!";

            return RedirectToAction("Manage", new { id = model.UserTypeId });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}