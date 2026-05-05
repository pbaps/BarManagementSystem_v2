using BarManagementSystem_v2.Areas.Members.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;

namespace BarManagementSystem_v2.Areas.Members.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. تسجيل الدخول
        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            if (User.Identity.IsAuthenticated)
            {
                // إذا كان مسجلاً للدخول كعضو، وجهه للوحة التحكم
                if (Session["UserType"] != null && (Session["UserType"].ToString() == "Graduate" || Session["UserType"].ToString() == "Advocate"))
                {
                    return RedirectToAction("Index", "Dashboard");
                }
                // إذا كان أدمن أو غيره، قم بتسجيل الخروج
                FormsAuthentication.SignOut();
            }
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Login(MemberLoginViewModel model, string returnUrl)
        {
            if (ModelState.IsValid)
            {
                var user = db.Users.Include(u => u.UserType)
                    .FirstOrDefault(u => u.IdentificationNumber == model.NationalIdNumber || u.Username == model.NationalIdNumber);

                if (user != null)
                {
                    if (PasswordHelper.VerifyPassword(model.Password, user.HashedPassword))
                    {
                        if (!user.IsActive)
                        {
                            ModelState.AddModelError("", "الحساب معطل. يرجى مراجعة النقابة.");
                            return View(model);
                        }

                        // تسجيل الدخول
                        FormsAuthentication.SetAuthCookie(user.Username, model.RememberMe);
                        SetSessionVariables(user);

                        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
                        return RedirectToAction("Index", "Dashboard");
                    }
                }
                ModelState.AddModelError("", "خطأ في اسم المستخدم أو كلمة المرور.");
            }
            return View(model);
        }

        [AllowAnonymous] // مهم جداً السماح للزوار برؤية هذه الصفحة لأن جلستهم قد انتهت بالفعل
        public ActionResult SessionExpired()
        {
            return View();
        }

        // 2. إنشاء حساب جديد
        [AllowAnonymous]
        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // 1. التحقق من التكرار
                if (db.Users.Any(u => u.IdentificationNumber == model.NationalIdNumber))
                {
                    ModelState.AddModelError("", "المستخدم مسجل مسبقاً في النظام.");
                    return View(model);
                }

                // 2. التحقق من الأهلية (ناجح في الامتحان، أو معفى، أو تم تجاوزه)
                var exam = db.ExamApplications.FirstOrDefault(e => e.NationalIdNumber == model.NationalIdNumber);

                // 💡 التعديل: إضافة "ناجح (بانتظار استكمال النواقص)" للحالات المؤهلة للتسجيل 💡
                bool isEligible = exam != null && (
                    exam.ExamResult == "ناجح" ||
                    exam.ExamResult == "معفى" ||
                    exam.Status == "معفى من الامتحان" ||
                    exam.Status == "استثناء" ||
                    exam.Status == "ناجح (بانتظار استكمال النواقص)"
                );

                if (!isEligible)
                {
                    if (exam == null)
                    {
                        ModelState.AddModelError("", "عذراً، لم يتم العثور على طلب انتساب بهذا الرقم.");
                    }
                    else
                    {
                        ModelState.AddModelError("", $"عذراً، لا يمكنك التسجيل. حالة طلبك الحالية هي: ({exam.Status}). التسجيل متاح فقط للمقبولين نهائياً والناجحين.");
                    }
                    return View(model);
                }

                using (var tr = db.Database.BeginTransaction())
                {
                    try
                    {
                        // =====================================================================
                        // 1. المعالجة الذكية للمفاتيح الأجنبية (توليدها تلقائياً إن لم تكن موجودة)
                        // =====================================================================

                        // أ. التأكد من وجود نوع المستخدم (Graduate)
                        var graduateType = db.UserTypes.FirstOrDefault(t => t.NameEnglish == "Graduate");
                        if (graduateType == null)
                        {
                            graduateType = new UserType { NameArabic = "خريج/متدرب", NameEnglish = "Graduate" };
                            db.UserTypes.Add(graduateType);
                            db.SaveChanges();
                        }

                        // ب. التأكد من وجود حالة الطلب (متدرب غير مستكمل)
                        var defaultStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "متدرب غير مستكمل" || s.Name == "طلب جديد");
                        if (defaultStatus == null)
                        {
                            defaultStatus = new ApplicationStatus { Name = "متدرب غير مستكمل" };
                            db.ApplicationStatuses.Add(defaultStatus);
                            db.SaveChanges();
                        }

                        // ج. التأكد من وجود نوع الهوية (هوية)
                        var defaultIdType = db.NationalIdTypes.FirstOrDefault(n => n.Name == "هوية");
                        if (defaultIdType == null)
                        {
                            defaultIdType = new NationalIdType { Name = "هوية" };
                            db.NationalIdTypes.Add(defaultIdType);
                            db.SaveChanges();
                        }

                        // =====================================================================
                        // 2. إنشاء الحسابات
                        // =====================================================================

                        // أ. إنشاء المستخدم (User)
                        var newUser = new User
                        {
                            Username = model.NationalIdNumber,
                            IdentificationNumber = model.NationalIdNumber,
                            FullName = exam.FullName ?? "غير محدد",
                            Email = string.IsNullOrEmpty(exam.Email) ? $"{model.NationalIdNumber}@pba.ps" : exam.Email,
                            HashedPassword = PasswordHelper.HashPassword(model.Password),
                            IsActive = true,
                            UserTypeId = graduateType.Id,
                            CreatedAt = DateTime.Now,
                            ProfilePicturePath = ""
                        };
                        db.Users.Add(newUser);
                        db.SaveChanges(); // حفظ مؤقت للحصول على Id

                        // ب. إنشاء ملف المتدرب (GraduateApplication)
                        var newApp = new GraduateApplication
                        {
                            UserId = newUser.Id,
                            NationalIdNumber = model.NationalIdNumber,
                            ArabicName = exam.FullName ?? "غير محدد",
                            EnglishName = "",
                            ApplicationStatusId = defaultStatus.Id,
                            ExamApplicationId = exam.Id,
                            TrainingStartDate = null,
                            SubmissionDate = DateTime.Now,

                            BirthDate = exam.BirthDate,
                            GenderId = exam.GenderId,

                            NationalIdTypeId = defaultIdType.Id,
                            Nationality = "فلسطينية",
                            BirthPlace = "غير محدد",

                            // ج. إضافة معلومات الاتصال (ContactInfo)
                            ContactInfo = new ContactInfo
                            {
                                Id = newUser.Id,
                                MobileNumber = exam.MobileNumber ?? "",
                                Email = exam.Email ?? "",
                                Governorate = "غير محدد",
                                City = "",
                                Street = ""
                            }
                        };
                        db.GraduateApplications.Add(newApp);
                        db.SaveChanges();

                        tr.Commit();

                        // دخول تلقائي
                        FormsAuthentication.SetAuthCookie(newUser.Username, false);
                        SetSessionVariables(newUser);
                        return RedirectToAction("CompleteProfile", "MyProfile");
                    }

                    // صيد أخطاء التحقق من البيانات (Validation)
                    catch (System.Data.Entity.Validation.DbEntityValidationException dbEx)
                    {
                        tr.Rollback();
                        foreach (var validationErrors in dbEx.EntityValidationErrors)
                        {
                            foreach (var validationError in validationErrors.ValidationErrors)
                            {
                                ModelState.AddModelError("", $"خطأ في حقل {validationError.PropertyName}: {validationError.ErrorMessage}");
                            }
                        }
                    }
                    // صيد أخطاء قاعدة البيانات (Update Exception - مثل القيود والمفاتيح الأجنبية)
                    catch (System.Data.Entity.Infrastructure.DbUpdateException updateEx)
                    {
                        tr.Rollback();
                        var innerException = updateEx.InnerException;
                        while (innerException?.InnerException != null)
                        {
                            innerException = innerException.InnerException;
                        }
                        ModelState.AddModelError("", "خطأ في قاعدة البيانات: " + (innerException?.Message ?? updateEx.Message));
                    }
                    catch (Exception ex)
                    {
                        tr.Rollback();
                        ModelState.AddModelError("", "حدث خطأ غير متوقع: " + ex.Message);
                    }
                }
            }
            return View(model);
        }

        // 3. الخروج
        public ActionResult LogOff()
        {
            FormsAuthentication.SignOut();
            Session.Abandon();
            return RedirectToAction("Login");
        }

        // دالة المساعدة لضبط الجلسة
        private void SetSessionVariables(User user)
        {
            Session["UserId"] = user.Id;
            Session["FullName"] = user.FullName; // تأكد من اسم الخاصية في User (FullName أو FullNameArabic)
            Session["UserType"] = user.UserType?.NameEnglish;
        }

 
        // ============================================================
        // 3. استعادة كلمة المرور (Forgot Password)
        // ============================================================
        [AllowAnonymous]
        public ActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = db.Users.FirstOrDefault(u => u.Email == model.Email);
                if (user == null)
                {
                    // أمان: لا تخبر المستخدم أن الإيميل غير موجود
                    return View("ForgotPasswordConfirmation");
                }

                // إنشاء التوكن
                var token = Guid.NewGuid().ToString();
                user.ResetPasswordToken = token;
                user.ResetPasswordTokenExpiration = DateTime.UtcNow.AddHours(1);
                db.SaveChanges();

                var resetLink = Url.Action("ResetPassword", "Account", new { token = token, area = "Members" }, protocol: Request.Url.Scheme);

                string subject = "استعادة كلمة المرور - نقابة المحامين";
                string body = $"لاستعادة كلمة المرور، اضغط على الرابط التالي: <a href='{resetLink}'>اضغط هنا</a>";

                await EmailService.SendEmailAsync(user.Email, subject, body);

                return View("ForgotPasswordConfirmation");
            }
            return View(model);
        }

        [AllowAnonymous]
        public ActionResult ResetPassword(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return View("Error");

            var user = db.Users.FirstOrDefault(u => u.ResetPasswordToken == token && u.ResetPasswordTokenExpiration > DateTime.UtcNow);
            if (user == null)
            {
                ViewBag.ErrorMessage = "الرابط غير صالح أو منتهي الصلاحية.";
                return View("ResetPasswordConfirmation");
            }

            var model = new ResetPasswordViewModel { Token = token, Email = user.Email };
            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = db.Users.FirstOrDefault(u => u.ResetPasswordToken == model.Token && u.ResetPasswordTokenExpiration > DateTime.UtcNow);
            if (user == null)
            {
                ViewBag.ErrorMessage = "حدث خطأ، يرجى المحاولة مرة أخرى.";
                return View("ResetPasswordConfirmation");
            }

            user.HashedPassword = PasswordHelper.HashPassword(model.Password);
            user.ResetPasswordToken = null;
            user.ResetPasswordTokenExpiration = null;
            db.SaveChanges();

            AuditService.LogAction("ResetPassword", "Account", $"User {user.Username} reset password.");

            return View("ResetPasswordConfirmation");
        }

        [AllowAnonymous]
        public ActionResult ResetPasswordConfirmation()
        {
            return View();
        }

        // ============================================================
        // 4. تغيير كلمة المرور للمستخدم المسجل (Change Password)
        // ============================================================
        [Authorize]
        [HttpGet]
        public ActionResult ChangePassword()
        {
            return View();
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            int userId = Convert.ToInt32(Session["UserId"]);
            var user = db.Users.Find(userId);

            if (user == null) return RedirectToAction("Login");

            // 1. التحقق من صحة كلمة المرور القديمة
            if (!PasswordHelper.VerifyPassword(model.OldPassword, user.HashedPassword))
            {
                ModelState.AddModelError("OldPassword", "كلمة المرور الحالية غير صحيحة.");
                return View(model);
            }

            // 2. تحديث وتشفير كلمة المرور الجديدة
            user.HashedPassword = PasswordHelper.HashPassword(model.NewPassword);
            db.SaveChanges();

            AuditService.LogAction("Change Password", "Account", $"User {user.Username} changed password from member portal.");

            TempData["SuccessMessage"] = "تم تغيير كلمة المرور بنجاح.";
            return RedirectToAction("Index", "Dashboard");
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
