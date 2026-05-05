using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Services;
using System;
using System.Linq;
using System.Web.Mvc;
using System.Globalization;
using System.Web;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    public class SystemSettingsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("SystemSettings_View"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var allSettings = db.SystemSettings.ToDictionary(s => s.SettingKey, s => s);

            string GetStringSetting(string key, string defaultValue = "") =>
                allSettings.ContainsKey(key) ? allSettings[key].SettingValue : defaultValue;

            var viewModel = new SystemSettingsViewModel
            {
                ExamRegistrationStartDate = DateTime.TryParse(GetStringSetting("ExamRegistrationStartDate"), out var start) ? start : DateTime.Now,
                ExamRegistrationEndDate = DateTime.TryParse(GetStringSetting("ExamRegistrationEndDate"), out var end) ? end : DateTime.Now.AddDays(30),

                MinHighSchoolScore = double.TryParse(GetStringSetting("MinHighSchoolScore"), NumberStyles.Any, CultureInfo.InvariantCulture, out var hsScore) ? hsScore : 75,
                MinBachelorScore = double.TryParse(GetStringSetting("MinBachelorScore"), NumberStyles.Any, CultureInfo.InvariantCulture, out var baScore) ? baScore : 65,

                IsExamFeeEnabled = bool.TryParse(GetStringSetting("IsExamFeeEnabled"), out var isFee) ? isFee : true,
                IsExamSystemEnabled = bool.TryParse(GetStringSetting("IsExamSystemEnabled"), out var isSystemEnabled) ? isSystemEnabled : true,

                RequiredTrainingHours = int.TryParse(GetStringSetting("RequiredTrainingHours"), out var hours) ? hours : 100,
                RenewalGracePeriodEndDate = DateTime.TryParse(GetStringSetting("RenewalGracePeriodEndDate"), out var grace) ? grace : new DateTime(DateTime.Now.Year, 3, 31),

                OfficeLatitude = GetStringSetting("Office_Latitude"),
                OfficeLongitude = GetStringSetting("Office_Longitude"),
                AllowedRadiusMeters = int.TryParse(GetStringSetting("Allowed_Radius_Meters"), out var rad) ? rad : 100,

                // 💡 التعديل هنا: جلب إعدادات الختم بنظام Key-Value
                IsStampEnabled = bool.TryParse(GetStringSetting("IsStampEnabled"), out var isStampEnabled) ? isStampEnabled : true
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(SystemSettingsViewModel viewModel, HttpPostedFileBase StampFile) // 💡 إضافة الباراميتر StampFile هنا
        {
            if (!PermissionHelper.HasPermission("SystemSettings_Edit"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                try
                {
                    UpdateSetting("ExamRegistrationStartDate", viewModel.ExamRegistrationStartDate.ToString("yyyy-MM-dd"), "بداية تسجيل الامتحانات");
                    UpdateSetting("ExamRegistrationEndDate", viewModel.ExamRegistrationEndDate.ToString("yyyy-MM-dd"), "نهاية تسجيل الامتحانات");
                    UpdateSetting("MinHighSchoolScore", viewModel.MinHighSchoolScore.ToString(CultureInfo.InvariantCulture), "معدل القبول ثانوية");
                    UpdateSetting("MinBachelorScore", viewModel.MinBachelorScore.ToString(CultureInfo.InvariantCulture), "معدل القبول جامعة");

                    UpdateSetting("IsExamFeeEnabled", viewModel.IsExamFeeEnabled.ToString(), "تفعيل رسوم الامتحان");
                    UpdateSetting("IsExamSystemEnabled", viewModel.IsExamSystemEnabled.ToString(), "تفعيل نظام امتحان القبول بالكامل");

                    UpdateSetting("RequiredTrainingHours", viewModel.RequiredTrainingHours.ToString(), "ساعات التدريب المطلوبة");
                    UpdateSetting("RenewalGracePeriodEndDate", viewModel.RenewalGracePeriodEndDate.ToString("yyyy-MM-dd"), "فترة سماح التجديد");

                    UpdateSetting("Office_Latitude", viewModel.OfficeLatitude ?? "", "إحداثيات المقر - خط العرض");
                    UpdateSetting("Office_Longitude", viewModel.OfficeLongitude ?? "", "إحداثيات المقر - خط الطول");
                    UpdateSetting("Allowed_Radius_Meters", viewModel.AllowedRadiusMeters.ToString(), "نطاق الحضور المسموح بالمتر");

                    // 💡 حفظ إعداد الختم الإلكتروني كـ Key-Value
                    UpdateSetting("IsStampEnabled", viewModel.IsStampEnabled.ToString(), "تفعيل ظهور الختم الإلكتروني في المطبوعات");

                    // 💡 معالجة حفظ ملف صورة الختم الجديد إذا تم رفعه
                    if (StampFile != null && StampFile.ContentLength > 0)
                    {
                        if (StampFile.ContentType == "image/png")
                        {
                            string path = Server.MapPath("~/Content/Images/official_stamp.png");
                            StampFile.SaveAs(path);
                        }
                        else
                        {
                            TempData["ErrorMessage"] = "يجب أن تكون صورة الختم بصيغة PNG.";
                            return RedirectToAction("Index");
                        }
                    }

                    db.SaveChanges();
                    AuditService.LogAction("Update Settings", "SystemSettings", "تم تحديث إعدادات النظام العامة.");
                    TempData["SuccessMessage"] = "تم حفظ الإعدادات بنجاح.";

                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "حدث خطأ أثناء الحفظ: " + ex.Message);
                }
            }

            return View(viewModel);
        }

        private void UpdateSetting(string key, string value, string description = "")
        {
            var setting = db.SystemSettings.Find(key);
            if (setting != null)
            {
                setting.SettingValue = value;
                if (string.IsNullOrEmpty(setting.Description)) setting.Description = description;
            }
            else
            {
                db.SystemSettings.Add(new SystemSetting { SettingKey = key, SettingValue = value, Description = description });
            }
        }


        // 1. شاشة التنبيه الخاصة بالأدمن 
        [HttpGet]
        public ActionResult YearlyRollover()
        {
            // 💡 التعديل هنا: فحص كلمة Admin
            if (Session["UserType"] == null || !Session["UserType"].ToString().ToLower().Contains("admin"))
                return RedirectToAction("Login", "AdminLogin", new { area = "Admin" });

            ViewBag.CurrentYear = DateTime.Now.Year;
            return View();
        }

        // 2. أمر التنفيذ اليدوي 
        // 2. أمر التنفيذ اليدوي 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ExecuteYearlyRollover()
        {
            // فحص كلمة Admin
            if (Session["UserType"] == null || !Session["UserType"].ToString().ToLower().Contains("admin"))
                return RedirectToAction("Login", "AdminLogin", new { area = "Admin" });

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    int currentYear = DateTime.Now.Year;

                    var pracStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "محامي مزاول");
                    var nonPracStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "محامي غير مزاول");

                    // 1. تحويل الحالات بأمان تام باستخدام Entity Framework (بدون SQL مباشر)
                    if (pracStatus != null && nonPracStatus != null)
                    {
                        // جلب جميع المحامين المزاولين حالياً
                        var lawyersToUpdate = db.GraduateApplications
                                                .Where(a => a.ApplicationStatusId == pracStatus.Id)
                                                .ToList();

                        // تغيير حالتهم إلى غير مزاول
                        foreach (var lawyer in lawyersToUpdate)
                        {
                            lawyer.ApplicationStatusId = nonPracStatus.Id;
                        }
                    }

                    // 2. تحديث الإعداد لفتح النظام (رفع جدار الصد)
                    var setting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "LastYearStatusFlipped");

                    if (setting == null)
                    {
                        db.SystemSettings.Add(new SystemSetting
                        {
                            SettingKey = "LastYearStatusFlipped",
                            SettingValue = currentYear.ToString(),
                            Description = "سنة آخر إغلاق سنوي للنظام"
                        });
                    }
                    else
                    {
                        setting.SettingValue = currentYear.ToString();
                    }

                    // حفظ جميع التعديلات دفعة واحدة (تحديث المحامين + تحديث الإعدادات)
                    db.SaveChanges();
                    transaction.Commit();

                    TempData["SuccessMessage"] = $"تم فتح النظام بنجاح لعام {currentYear} وتحويل جميع المزاولين لغير مزاولين.";
                    return RedirectToAction("Index", "Home", new { area = "Admin" });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "حدث خطأ أثناء التنفيذ: " + ex.Message;
                    return RedirectToAction("YearlyRollover");
                }
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}