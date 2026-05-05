using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using BarManagementSystem_v2.ViewModels;
using System.Linq;
using System.Web.Mvc;
using System.Web.Security;
using System.Data.Entity;
 

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    public class AdminLoginController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. تسجيل الدخول (GET)
        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            if (User.Identity.IsAuthenticated)
                return RedirectToAction("Index", "Home", new { area = "Admin" });

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model, string returnUrl)
        {
            if (!ModelState.IsValid) return View(model);

            // 1. كود إصلاح الصلاحيات الفوري (يُنفذ قبل فحص المستخدم لضمان جهوزية البيانات)
            var adminRole = db.UserTypes.FirstOrDefault(r => r.NameEnglish == "Admin");
            if (adminRole != null)
            {
                var allPerms = db.Permissions.ToList();
                var currentAdminPerms = db.UserTypePermissions
                                          .Where(up => up.UserTypeId == adminRole.Id)
                                          .Select(up => up.PermissionId).ToList();

                foreach (var p in allPerms)
                {
                    if (!currentAdminPerms.Contains(p.Id))
                    {
                        db.UserTypePermissions.Add(new UserTypePermission { UserTypeId = adminRole.Id, PermissionId = p.Id });
                    }
                }
                db.SaveChanges();
            }

            // 2. البحث عن المستخدم (تأكد من عمل Include للـ UserType)
            var user = db.Users.Include(u => u.UserType)
                               .FirstOrDefault(u => u.Username == model.Username);

            if (user != null && PasswordHelper.VerifyPassword(model.Password, user.HashedPassword))
            {
                if (!user.IsActive)
                {
                    ModelState.AddModelError("", "الحساب معطل.");
                    return View(model);
                }

                // 3. بناء الجلسة (Session)
                Session["UserId"] = user.Id;
                Session["FullName"] = user.FullName;
                Session["UserType"] = user.UserType.NameArabic;
                Session["UserTypeEng"] = user.UserType.NameEnglish;
                Session["ProfilePicturePath"] = user.ProfilePicturePath;
                Session["UserTypeId"] = user.UserTypeId;

                // 💡 الربط الجوهري: تخزين رقم عضو المجلس في الجلسة 💡
                Session["BoardMemberId"] = user.BoardMemberId;

                // 4. إنشاء الكوكيز
                FormsAuthentication.SetAuthCookie(user.Username, model.RememberMe);

                AuditService.LogAction("تسجيل دخول", "AdminLogin", $"نجاح دخول: {user.Username}");

                // 💡 5. التوجيه الذكي (Smart Routing)

                // إذا كان المستخدم هو "أمين السر" (تأكد من مطابقة الاسم الذي أضفته في جدول الصلاحيات)
                if (user.UserType.NameArabic.Contains("أمين") || user.UserType.NameArabic.Contains("أمانة"))
                {
                    return RedirectToAction("Index", "SecretaryDashboard", new { area = "Admin" });
                }
                // إذا كان المستخدم عضو مجلس عادي
                else if (user.UserType.NameEnglish == "CouncilMember" || user.UserType.NameArabic.Contains("مجلس"))
                {
                    return RedirectToAction("Index", "CouncilMemberTasks", new { area = "Admin" });
                }

                // التوجيه الافتراضي للموظفين والمدراء
                if (Url.IsLocalUrl(returnUrl) && returnUrl.Length > 1) return Redirect(returnUrl);
                return RedirectToAction("Index", "Home", new { area = "Admin" });

 
            }

            ModelState.AddModelError("", "بيانات الدخول غير صحيحة.");
            return View(model);
        }

        // 3. تأكيد تسجيل الخروج
        public ActionResult LogOffConfirmation() => View();

        // 4. تسجيل الخروج (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LogOff()
        {
            Session.Clear();
            FormsAuthentication.SignOut();
            Session.Abandon();
            return RedirectToAction("Login");
        }

        // 5. صفحة انتهاء الجلسة
        [AllowAnonymous]
        public ActionResult SessionExpired()
        {
            return View();
        }

        // 6. صفحة رفض الوصول
        [AllowAnonymous]
        public ActionResult AccessDenied()
        {
            return View();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}