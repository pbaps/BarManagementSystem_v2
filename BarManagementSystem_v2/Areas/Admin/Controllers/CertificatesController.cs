using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class CertificatesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. شاشة إعداد الإفادة
        [HttpGet]
        public ActionResult Generate(int id)
        {
            if (!PermissionHelper.HasPermission("Certificates_Issue"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var app = db.GraduateApplications.Include("ApplicationStatus").FirstOrDefault(a => a.Id == id);
            if (app == null) return HttpNotFound();

            var model = new CertificateGeneratorViewModel
            {
                AdvocateId = app.Id,
                AdvocateName = app.ArabicName,
                MembershipNumber = app.TraineeSerialNo ?? "غير محدد",
                PracticeDate = app.PracticeStartDate?.ToString("yyyy/MM/dd") ?? app.TrainingStartDate?.ToString("yyyy/MM/dd") ?? "غير محدد",
                RegistryType = app.ApplicationStatus?.Name ?? "مزاول",
                RegistryYear = DateTime.Now.Year.ToString()
            };

            PrepareViewBags();
            return View(model);
        }

        // 2. معالجة الإفادة وتوجيهها للطباعة
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Generate(CertificateGeneratorViewModel model)
        {
            if (!PermissionHelper.HasPermission("Certificates_Issue"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                // تحديد المسمى الوظيفي للموقع بناءً على اختياره
                model.SignatoryTitle = GetSignatoryTitle(model.SignatoryName);

                // توجيه البيانات لصفحة الطباعة
                return View("Print", model);
            }

            PrepareViewBags();
            return View(model);
        }

        // دوال مساعدة لتحضير القوائم
        private void PrepareViewBags()
        {
            // قائمة أنواع الإفادات
            ViewBag.CertificateTypes = new SelectList(new List<SelectListItem>
            {
                new SelectListItem { Text = "إفادة ممارسة مهنة (مزاولة)", Value = "Practice" },
                new SelectListItem { Text = "كتاب فتح حساب بنكي جاري", Value = "OpenBank" },
                new SelectListItem { Text = "كتاب تفعيل حساب بنكي جاري", Value = "ActivateBank" }
            }, "Value", "Text");

            // قائمة أعضاء المجلس (يمكنك لاحقاً جلبها من قاعدة البيانات)
            ViewBag.Signatories = new SelectList(new List<SelectListItem>
            {
                new SelectListItem { Text = "زياد عطا النجار", Value = "زياد عطا النجار" },
                new SelectListItem { Text = "عبد العزيز الغلاييني", Value = "عبد العزيز الغلاييني" },
                new SelectListItem { Text = "علي الدن", Value = "علي الدن" },
                new SelectListItem { Text = "صافي الدحدوح", Value = "صافي الدحدوح" } // أمثلة
            }, "Value", "Text");
        }

        private string GetSignatoryTitle(string name)
        {
            switch (name)
            {
                case "زياد عطا النجار": return "أمين السر";
                case "عبد العزيز الغلاييني": return "نائب نقيب المحامين";
                case "علي الدن": return "أمين الصندوق";
                default: return "عضو مجلس النقابة";
            }
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}