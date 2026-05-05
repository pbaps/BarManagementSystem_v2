using BarManagementSystem_v2.Models;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Controllers
{
    [Authorize]
    public class ApplicantPortalController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Login(string returnUrl)
        {
            if (User.Identity.IsAuthenticated) return RedirectToAction("Index");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(BarManagementSystem_v2.ViewModels.ApplicantLoginViewModel model, string returnUrl)
        {
            if (ModelState.IsValid)
            {
                var application = db.ExamApplications.FirstOrDefault(a =>
                    (a.NationalIdNumber == model.Username || a.Email == model.Username) && a.IsAccountCreated);

                if (application != null)
                {
                    string hashedInput = BarManagementSystem_v2.Helpers.PasswordHelper.HashPassword(model.Password);
                    if (application.TemporaryPassword == hashedInput)
                    {
                        System.Web.Security.FormsAuthentication.SetAuthCookie(application.NationalIdNumber, false);
                        if (Url.IsLocalUrl(returnUrl) && returnUrl.Length > 1 && returnUrl.StartsWith("/")
                            && !returnUrl.StartsWith("//") && !returnUrl.StartsWith("/\\"))
                        {
                            return Redirect(returnUrl);
                        }
                        return RedirectToAction("Index");
                    }
                }
                ModelState.AddModelError("", "بيانات الدخول غير صحيحة، أو أن حسابك لم يُعتمد بعد.");
            }
            return View(model);
        }

        [AllowAnonymous]
        public ActionResult Logout()
        {
            System.Web.Security.FormsAuthentication.SignOut();
            return RedirectToAction("Login");
        }

        // =========================================================
        // 1. الشاشة الرئيسية للبوابة
        // =========================================================
        public ActionResult Index()
        {
            string currentUsername = User.Identity.Name;

            // 💡 إضافة: منع الإداريين من دخول بوابة الخريجين وتوجيههم للوحة التحكم
            if (Session["UserTypeId"] != null)
            {
                return RedirectToAction("Index", "Home", new { area = "Admin" });
            }

            var application = db.ExamApplications
                .FirstOrDefault(a => a.NationalIdNumber == currentUsername)
                ?? db.ExamApplications.FirstOrDefault(a => a.Email == currentUsername);

            if (application == null)
            {
                // عرض رسالة لطيفة بدلاً من خطأ 404
                TempData["ErrorMessage"] = "لم يتم العثور على طلب مرتبط بحسابك، أو أنك تستخدم حساباً إدارياً.";
                return RedirectToAction("Login");
            }

            var activeVoucher = db.PaymentVouchers
                .Include(v => v.VoucherDetails.Select(d => d.FeeType))
                .OrderByDescending(v => v.IssueDate)
                .FirstOrDefault(v => v.CheckNumber == application.FullName && v.Status != "مسدد" && v.Status != "ملغى");

            ViewBag.ActiveVoucher = activeVoucher;

            var gradApp = db.GraduateApplications
                .Include(g => g.Supervisor)
                .Include(g => g.ApplicationStatus)
                .FirstOrDefault(g => g.NationalIdNumber == application.NationalIdNumber);

            ViewBag.GradApp = gradApp;

            return View(application);
        }

        // =========================================================
        // 2. دوال ما بعد النجاح (تحديد المشرف ورفع النماذج)
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignSupervisor(string supervisorIdNumber)
        {
            string currentUsername = User.Identity.Name;
            var examApp = db.ExamApplications.FirstOrDefault(a => a.NationalIdNumber == currentUsername);
            if (examApp == null) return HttpNotFound();

            // البحث عن المحامي المشرف (يجب أن يكون محامي مزاول)
            var supervisor = db.GraduateApplications.FirstOrDefault(g => g.NationalIdNumber == supervisorIdNumber && g.ApplicationStatus.Name == "محامي مزاول");
            if (supervisor == null)
            {
                TempData["ErrorMessage"] = "لم يتم العثور على محامي مزاول بهذا الرقم، يرجى التأكد من الرقم الصحيح.";
                return RedirectToAction("Index");
            }

            // إنشاء ملف المتدرب إذا لم يكن موجوداً
            var gradApp = db.GraduateApplications.FirstOrDefault(g => g.NationalIdNumber == currentUsername);
            if (gradApp == null)
            {
                var initialStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "طلب جديد");
                var defaultIdType = db.NationalIdTypes.FirstOrDefault(); // افتراضي: هوية وطنية

                gradApp = new GraduateApplication
                {
                    ArabicName = examApp.FullName,
                    NationalIdNumber = examApp.NationalIdNumber,
                    NationalIdTypeId = defaultIdType?.Id ?? 1,
                    BirthDate = examApp.BirthDate,
                    GenderId = examApp.GenderId,
                    ExamApplicationId = examApp.Id,
                    SubmissionDate = DateTime.Now,
                    SupervisorId = supervisor.Id,
                    ApplicationStatusId = initialStatus?.Id ?? 1
                };
                db.GraduateApplications.Add(gradApp);
            }
            else
            {
                gradApp.SupervisorId = supervisor.Id;
            }

            db.SaveChanges();
            TempData["SuccessMessage"] = "تم تعيين المشرف بنجاح. يمكنك الآن طباعة نموذج الموافقة.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult PrintSupervisorForm(int id)
        {
            var gradApp = db.GraduateApplications.Include(g => g.Supervisor).FirstOrDefault(g => g.Id == id);
            if (gradApp == null || gradApp.NationalIdNumber != User.Identity.Name) return HttpNotFound();

            return View(gradApp); // سنقوم بإنشاء هذا الـ View لاحقاً للطباعة
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadSupervisorForm(HttpPostedFileBase formFile)
        {
            string currentUsername = User.Identity.Name;
            var gradApp = db.GraduateApplications.FirstOrDefault(g => g.NationalIdNumber == currentUsername);

            if (gradApp == null) return HttpNotFound();

            if (formFile != null && formFile.ContentLength > 0)
            {
                try
                {
                    string fileName = Path.GetFileName(formFile.FileName);
                    string ext = Path.GetExtension(fileName);
                    string uniqueName = $"SupervisorApproval_{gradApp.Id}_{Guid.NewGuid()}{ext}";
                    string dirPath = Server.MapPath("~/Uploads/TrainingForms");

                    if (!Directory.Exists(dirPath)) Directory.CreateDirectory(dirPath);

                    formFile.SaveAs(Path.Combine(dirPath, uniqueName));

                    gradApp.SupervisorApprovalPath = $"/Uploads/TrainingForms/{uniqueName}";

                    // تحويل الحالة لموظف التدريب لكي يراجعها
                    var reviewStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "قيد المراجعة المبدئية");
                    if (reviewStatus != null) gradApp.ApplicationStatusId = reviewStatus.Id;

                    db.SaveChanges();
                    TempData["SuccessMessage"] = "تم رفع النموذج بنجاح. يرجى الانتظار حتى يتم اعتماده من قسم شؤون المتدربين.";
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = "حدث خطأ أثناء رفع الملف: " + ex.Message;
                }
            }
            else
            {
                TempData["ErrorMessage"] = "الرجاء اختيار ملف النموذج أولاً.";
            }

            return RedirectToAction("Index");
        }

        // =========================================================
        // 3. دوال الرفع المالي والطباعة (تم برمجتها مسبقاً)
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadBankReceipt(int voucherId, HttpPostedFileBase receiptImage)
        {
            var voucher = db.PaymentVouchers.Find(voucherId);
            if (voucher == null) return HttpNotFound();

            if (receiptImage != null && receiptImage.ContentLength > 0)
            {
                try
                {
                    string fileName = Path.GetFileName(receiptImage.FileName);
                    string ext = Path.GetExtension(fileName);
                    string uniqueName = $"Receipt_{voucherId}_{Guid.NewGuid()}{ext}";
                    string dirPath = Server.MapPath("~/Uploads/BankReceipts");

                    if (!Directory.Exists(dirPath)) Directory.CreateDirectory(dirPath);

                    receiptImage.SaveAs(Path.Combine(dirPath, uniqueName));

                    voucher.UploadedReceiptPath = $"/Uploads/BankReceipts/{uniqueName}";
                    voucher.IsReceiptUploaded = true;
                    voucher.Status = "بانتظار التدقيق المالي";
                    db.Entry(voucher).State = EntityState.Modified;

                    var app = db.ExamApplications.FirstOrDefault(a => a.FullName == voucher.CheckNumber);
                    if (app != null)
                    {
                        app.Status = "بانتظار التدقيق المالي";
                        db.Entry(app).State = EntityState.Modified;
                    }

                    db.SaveChanges();
                    TempData["SuccessMessage"] = "تم رفع إيصال الدفع بنجاح. يرجى الانتظار حتى يتم اعتماده من قسم المالية.";
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = "حدث خطأ أثناء رفع الصورة: " + ex.Message;
                }
            }
            else
            {
                TempData["ErrorMessage"] = "الرجاء اختيار صورة الإيصال أولاً.";
            }

            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult PrintVoucher(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);

            string currentUsername = User.Identity.Name;

            var app = db.ExamApplications.FirstOrDefault(a => a.NationalIdNumber == currentUsername || a.Email == currentUsername);
            if (app == null) return HttpNotFound("لا يوجد طلب مرتبط بحسابك.");

            var voucher = db.PaymentVouchers
                .Include(v => v.GraduateApplication)
                .Include(v => v.VoucherDetails.Select(d => d.FeeType))
                .Include(v => v.VoucherDetails.Select(d => d.BankAccount))
                .FirstOrDefault(v => v.Id == id && v.CheckNumber == app.FullName);

            if (voucher == null) return HttpNotFound("القسيمة غير موجودة أو لا تملك صلاحية لعرضها.");

            ViewBag.CurrencySymbol = "₪";
            ViewBag.AmountInWords = "فقط " + voucher.TotalAmount.ToString("N2") + " شيكل لا غير";

            return View("~/Areas/Admin/Views/PaymentVouchers/PrintVoucher.cshtml", voucher);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}