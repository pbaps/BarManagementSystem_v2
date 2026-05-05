using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
 
using System;
using System.IO;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. عرض الملف الشخصي
        public ActionResult Index()
        {
            // ✅ التحقق من الصلاحية
            if (!PermissionHelper.HasPermission("Profile_View"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            int userId = (int)Session["UserId"];
            var user = db.Users.Find(userId);
            if (user == null) return RedirectToAction("LogOff", "AdminLogin");

            var model = new ProfileViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                Email = user.Email,
                CurrentProfileImagePath = user.ProfilePicturePath
            };

            return View(model);
        }

        // 2. تحديث البيانات
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Update(ProfileViewModel model)
        {
            // ✅ التحقق من الصلاحية
            if (!PermissionHelper.HasPermission("Profile_Edit"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            int userId = (int)Session["UserId"];
            var user = db.Users.Find(userId);
            if (user == null) return RedirectToAction("LogOff", "AdminLogin");

            // التحقق من صحة كلمة المرور الحالية لتغيير البيانات الحساسة
            if (!string.IsNullOrEmpty(model.CurrentPassword))
            {
                if (!PasswordHelper.VerifyPassword(model.CurrentPassword, user.HashedPassword))
                {
                    ModelState.AddModelError("CurrentPassword", "كلمة المرور الحالية غير صحيحة");
                }
            }

            if (ModelState.IsValid)
            {
                user.FullName = model.FullName;
                user.Email = model.Email;

                if (!string.IsNullOrEmpty(model.NewPassword))
                {
                    user.HashedPassword = PasswordHelper.HashPassword(model.NewPassword);
                }

                if (model.ProfileImageFile != null && model.ProfileImageFile.ContentLength > 0)
                {
                    string fileName = Guid.NewGuid() + Path.GetExtension(model.ProfileImageFile.FileName);
                    string path = Path.Combine(Server.MapPath("~/Content/Uploads/Profiles"), fileName);

                    if (!Directory.Exists(Server.MapPath("~/Content/Uploads/Profiles")))
                        Directory.CreateDirectory(Server.MapPath("~/Content/Uploads/Profiles"));

                    model.ProfileImageFile.SaveAs(path);
                    user.ProfilePicturePath = "~/Content/Uploads/Profiles/" + fileName;
                    Session["ProfilePicturePath"] = user.ProfilePicturePath;
                }

                Session["FullName"] = user.FullName;
                db.SaveChanges();

                // ✅ سجل التدقيق (Audit Log)
                AuditService.LogAction("تعديل ملف شخصي", "Profile", $"قام {user.Username} بتحديث بياناته الشخصية.");

                TempData["SuccessMessage"] = "تم تحديث البيانات بنجاح";
                return RedirectToAction("Index");
            }

            model.Username = user.Username;
            model.CurrentProfileImagePath = user.ProfilePicturePath;
            return View("Index", model);
        }
    }
}