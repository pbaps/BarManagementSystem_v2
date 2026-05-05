using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    public class UsersController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // دالة موحدة لتعبئة القوائم المنسدلة (تستخدم في الإضافة والتعديل)
        private void PopulateDropdowns(int? selectedUserTypeId = null, int? selectedBoardMemberId = null)
        {
            ViewBag.UserTypes = new SelectList(db.UserTypes, "Id", "NameArabic", selectedUserTypeId);
            // جلب الأعضاء الفعالين فقط للربط
            ViewBag.BoardMembers = new SelectList(db.BoardMembers.Where(m => m.IsActive), "Id", "Name", selectedBoardMemberId);
        }

        // 1. عرض القائمة
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("Users"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var users = db.Users.Include(u => u.UserType).Include(u => u.BoardMember).ToList();
            var viewModels = users.Select(u => new UserViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Username = u.Username,
                Email = u.Email,
                IsActive = u.IsActive,
                UserTypeName = u.UserType.NameArabic,
                CurrentProfileImagePath = u.ProfilePicturePath,
                BoardMemberId = u.BoardMemberId // إضافة الربط للـ ViewModel
            }).ToList();

            return View(viewModels);
        }

        // 2. إنشاء مستخدم (GET)
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("Users_Create"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            PopulateDropdowns();
            return View(new UserViewModel { IsActive = true });
        }

        // 3. إنشاء مستخدم (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(UserViewModel model)
        {
            if (!PermissionHelper.HasPermission("Users_Create"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                // التحقق من تكرار اسم المستخدم
                if (db.Users.Any(u => u.Username == model.Username))
                {
                    ModelState.AddModelError("Username", "اسم المستخدم موجود مسبقاً.");
                    PopulateDropdowns(model.UserTypeId, model.BoardMemberId);
                    return View(model);
                }

                var user = new User
                {
                    FullName = model.FullName,
                    Username = model.Username,
                    Email = model.Email,
                    UserTypeId = model.UserTypeId,
                    BoardMemberId = model.BoardMemberId, // 💡 حفظ الربط هنا
                    IsActive = model.IsActive,
                    CreatedAt = DateTime.Now,
                    HashedPassword = PasswordHelper.HashPassword(model.Password)
                };

                // معالجة صورة الملف الشخصي
                if (model.ProfileImageFile != null && model.ProfileImageFile.ContentLength > 0)
                {
                    string fileName = Guid.NewGuid() + Path.GetExtension(model.ProfileImageFile.FileName);
                    string uploadDir = Server.MapPath("~/Content/Uploads/Profiles");
                    if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                    string path = Path.Combine(uploadDir, fileName);
                    model.ProfileImageFile.SaveAs(path);
                    user.ProfilePicturePath = "~/Content/Uploads/Profiles/" + fileName;
                }

                db.Users.Add(user);
                db.SaveChanges();

                AuditService.LogAction("إضافة مستخدم", "Users", $"تم إنشاء مستخدم: {user.Username} مربوط بعضو مجلس: {user.BoardMemberId}");
                TempData["SweetSuccess"] = "تم إنشاء حساب المستخدم بنجاح.";
                return RedirectToAction("Index");
            }

            PopulateDropdowns(model.UserTypeId, model.BoardMemberId);
            return View(model);
        }

        // 4. تعديل مستخدم (GET)
        public ActionResult Edit(int id)
        {
            if (!PermissionHelper.HasPermission("Users_Edit"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var user = db.Users.Find(id);
            if (user == null) return HttpNotFound();

            var viewModel = new UserViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                Email = user.Email,
                UserTypeId = user.UserTypeId,
                BoardMemberId = user.BoardMemberId, // 💡 تحميل الربط الحالي
                IsActive = user.IsActive,
                CurrentProfileImagePath = user.ProfilePicturePath
            };

            PopulateDropdowns(user.UserTypeId, user.BoardMemberId);
            return View(viewModel);
        }

        // 5. تعديل مستخدم (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(UserViewModel model)
        {
            if (!PermissionHelper.HasPermission("Users_Edit"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            // إزالة التحقق من كلمة المرور في حال لم يتم إدخالها (للاحتفاظ بالقديمة)
            if (model.Id > 0 && string.IsNullOrEmpty(model.Password))
                ModelState.Remove("Password");

            if (ModelState.IsValid)
            {
                var user = db.Users.Find(model.Id);
                if (user == null) return HttpNotFound();

                user.FullName = model.FullName;
                user.Username = model.Username;
                user.Email = model.Email;
                user.UserTypeId = model.UserTypeId;
                user.BoardMemberId = model.BoardMemberId; // 💡 تحديث الربط هنا
                user.IsActive = model.IsActive;

                if (!string.IsNullOrEmpty(model.Password))
                    user.HashedPassword = PasswordHelper.HashPassword(model.Password);

                if (model.ProfileImageFile != null)
                {
                    string fileName = Guid.NewGuid() + Path.GetExtension(model.ProfileImageFile.FileName);
                    string path = Path.Combine(Server.MapPath("~/Content/Uploads/Profiles"), fileName);
                    model.ProfileImageFile.SaveAs(path);
                    user.ProfilePicturePath = "~/Content/Uploads/Profiles/" + fileName;
                }

                db.SaveChanges();
                AuditService.LogAction("تعديل مستخدم", "Users", $"تم تحديث بيانات: {user.Username}");
                TempData["SweetSuccess"] = "تم تحديث بيانات المستخدم بنجاح.";
                return RedirectToAction("Index");
            }

            PopulateDropdowns(model.UserTypeId, model.BoardMemberId);
            return View(model);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}