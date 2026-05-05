using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    public class UserTypesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // عرض قائمة المسميات الوظيفية
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("UserTypes")) return RedirectToAction("AccessDenied", "AdminLogin");
            return View(db.UserTypes.ToList());
        }

        // إضافة أو تعديل مسمى وظيفي (عبر Modal)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Save(int id, string nameArabic, string nameEnglish)
        {
            if (!PermissionHelper.HasPermission("UserTypes")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (string.IsNullOrWhiteSpace(nameArabic) || string.IsNullOrWhiteSpace(nameEnglish))
            {
                TempData["ErrorMessage"] = "يجب إدخال اسم الصلاحية باللغتين.";
                return RedirectToAction("Index");
            }

            if (id == 0) // إضافة جديد
            {
                db.UserTypes.Add(new UserType { NameArabic = nameArabic, NameEnglish = nameEnglish });
                TempData["SuccessMessage"] = "تمت إضافة المسمى الوظيفي بنجاح.";
            }
            else // تعديل
            {
                var role = db.UserTypes.Find(id);
                if (role != null)
                {
                    role.NameArabic = nameArabic;
                    role.NameEnglish = nameEnglish;
                    TempData["SuccessMessage"] = "تم تعديل المسمى الوظيفي بنجاح.";
                }
            }
            db.SaveChanges();
            // 💡 توثيق تغييرات الأدوار
            string action = id == 0 ? "Add Role" : "Edit Role";
            AuditService.LogAction(action, "UserTypes", $"Role: {nameEnglish} ({nameArabic})");
            return RedirectToAction("Index");
        }

        // حذف مسمى وظيفي
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            if (!PermissionHelper.HasPermission("UserTypes")) return RedirectToAction("AccessDenied", "AdminLogin");

            var role = db.UserTypes.Find(id);
            if (role != null)
            {
                // ⛔ حماية: منع حذف دور "مدير النظام" الأساسي
                if (role.NameEnglish == "Admin")
                {
                    TempData["ErrorMessage"] = "لا يمكن حذف دور مدير النظام الأساسي!";
                    return RedirectToAction("Index");
                }

                // ⛔ التحقق مما إذا كان هناك مستخدمون مرتبطون بهذا الدور
                bool hasUsers = db.Users.Any(u => u.UserTypeId == id);
                if (hasUsers)
                {
                    TempData["ErrorMessage"] = "لا يمكن حذف هذا المسمى الوظيفي لوجود موظفين مسجلين عليه حالياً. يرجى نقلهم لمسمى آخر أولاً.";
                }
                else
                {
                    var roleName = role.NameEnglish; // للاحتفاظ بالاسم قبل الحذف
                    // يجب أيضاً حذف الصلاحيات المرتبطة بهذا الدور من الجدول الوسيط
                    var rolePermissions = db.UserTypePermissions.Where(p => p.UserTypeId == id);
                    db.UserTypePermissions.RemoveRange(rolePermissions);

                    db.UserTypes.Remove(role);
                    db.SaveChanges();
                    AuditService.LogAction("Delete Role", "UserTypes", $"Deleted Role ID {id} ({roleName}) and its permissions.");
                    TempData["SuccessMessage"] = "تم حذف المسمى الوظيفي بنجاح.";
                }
            }
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}