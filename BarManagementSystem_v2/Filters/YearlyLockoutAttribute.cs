using BarManagementSystem_v2.Models;
using System;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Filters
{
    public class YearlyLockoutAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            string controller = filterContext.RouteData.Values["controller"]?.ToString().ToLower();
            string action = filterContext.RouteData.Values["action"]?.ToString().ToLower();

            // 1. استثناء شاشات تسجيل الدخول وشاشة الصيانة لكي لا ندخل في حلقة مفرغة (Loop)
            if (controller == "account" || controller == "adminlogin" || controller == "maintenance")
            {
                base.OnActionExecuting(filterContext);
                return;
            }

            int currentYear = DateTime.Now.Year;

            // 2. فحص حالة الإغلاق السنوي من قاعدة البيانات
            using (var db = new ApplicationDbContext())
            {
                // 💡 التعديل هنا: استخدام SettingKey بدلاً من Key
                var setting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "LastYearStatusFlipped");

                // 💡 التعديل هنا: استخدام SettingValue بدلاً من Value
                int lastFlippedYear = setting != null ? int.Parse(setting.SettingValue) : (currentYear - 1);

                // 3. هل دخلنا في سنة جديدة ولم يتم الإغلاق بعد؟ (إقفال النظام!)
                if (lastFlippedYear < currentYear)
                {
                    // 💡 البحث عن كلمة admin في اسم الصلاحية بدلاً من الاعتماد على رقم الـ ID
                    bool isAdmin = filterContext.HttpContext.Session["UserType"] != null &&
                                   filterContext.HttpContext.Session["UserType"].ToString().ToLower().Contains("admin");
                    // إذا كان أدمن ويحاول الوصول لشاشة "تنفيذ الإغلاق"، دعه يمر
                    if (isAdmin && controller == "systemsettings" && (action == "yearlyrollover" || action == "executeyearlyrollover"))
                    {
                        base.OnActionExecuting(filterContext);
                        return;
                    }

                    // 4. توجيه إجباري حسب الصلاحية:
                    if (isAdmin)
                    {
                        filterContext.Result = new RedirectResult("~/Admin/SystemSettings/YearlyRollover");
                    }
                    else
                    {
                        filterContext.Result = new RedirectResult("~/Maintenance/SystemLocked");
                    }
                }
            }

            base.OnActionExecuting(filterContext);
        }
    }
}