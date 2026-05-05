using BarManagementSystem_v2.Models;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class PensionSettingsController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. عرض شاشة الإعدادات
        [HttpGet]
        public ActionResult Index()
        {
            // التحقق من الصلاحيات (استبدلها بنظام الصلاحيات الخاص بك)
            if (Session["UserType"] == null || !Session["UserType"].ToString().ToLower().Contains("admin"))
                return RedirectToAction("Login", "AdminLogin", new { area = "Admin" });

            // جلب الإعدادات، أو إنشاء صف جديد إذا كانت الداتابيز فارغة
            var settings = db.PensionSettings.FirstOrDefault();
            if (settings == null)
            {
                settings = new PensionSetting();
                db.PensionSettings.Add(settings);
                db.SaveChanges();
            }

            return View(settings);
        }

        // 2. حفظ التعديلات
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(PensionSetting model)
        {
            if (Session["UserType"] == null || !Session["UserType"].ToString().ToLower().Contains("admin"))
                return RedirectToAction("Login", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                var existingSettings = db.PensionSettings.Find(model.Id);
                if (existingSettings != null)
                {
                    // تحديث القيم
                    existingSettings.NormalRetirementMinAge = model.NormalRetirementMinAge;
                    existingSettings.NormalRetirementMinYears = model.NormalRetirementMinYears;
                    existingSettings.MedicalRetirementMinAge = model.MedicalRetirementMinAge;
                    existingSettings.MedicalRetirementMinYears = model.MedicalRetirementMinYears;
                    existingSettings.DeceasedRetirementMinYears = model.DeceasedRetirementMinYears;

                    existingSettings.PensionAmountPerYear = model.PensionAmountPerYear;
                    existingSettings.ActiveZamalhAmount = model.ActiveZamalhAmount;

                    existingSettings.GlobalEmergencyDiscountRate = model.GlobalEmergencyDiscountRate;
                    existingSettings.EmergencyNotes = model.EmergencyNotes;

                    db.Entry(existingSettings).State = EntityState.Modified;
                    db.SaveChanges();

                    TempData["SuccessMessage"] = "تم تحديث قوانين ومعايير التقاعد بنجاح.";
                    return RedirectToAction("Index");
                }
            }

            TempData["ErrorMessage"] = "يرجى التأكد من إدخال جميع الأرقام بشكل صحيح.";
            return View(model);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}