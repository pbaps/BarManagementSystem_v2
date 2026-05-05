using System.Collections.Generic;
using System.Linq;
using System.Web;
using BarManagementSystem_v2.Models;

namespace BarManagementSystem_v2.Helpers
{
    public static class PermissionHelper
    {
        public static bool HasPermission(string permissionName)
        {
            // 1. التحقق من وجود الجلسة
            if (HttpContext.Current.Session["UserTypeId"] == null)
            {
                return false;
            }

            // 2. التحقق مما إذا كانت الصلاحيات مخزنة مسبقاً في الـ Session
            var cachedPermissions = HttpContext.Current.Session["UserPermissions"] as List<string>;

            // 3. إذا لم تكن مخزنة (أول مرة يفتح فيها الصفحة بعد تسجيل الدخول)
            if (cachedPermissions == null)
            {
                int userTypeId = 0;
                if (!int.TryParse(HttpContext.Current.Session["UserTypeId"].ToString(), out userTypeId))
                {
                    return false;
                }

                // نفتح اتصال بقاعدة البيانات لمرة واحدة فقط
                using (var db = new ApplicationDbContext())
                {
                    // نجلب "أسماء" كل الصلاحيات التي يمتلكها هذا الدور ونضعها في قائمة (List)
                    cachedPermissions = db.UserTypePermissions
                        .Where(p => p.UserTypeId == userTypeId)
                        .Select(p => p.Permission.Name)
                        .ToList();
                }

                // نحفظ القائمة في الـ Session للمرات القادمة
                HttpContext.Current.Session["UserPermissions"] = cachedPermissions;
            }

            // 4. التحقق السريع من الذاكرة (هل القائمة تحتوي على اسم الصلاحية المطلوبة؟)
            return cachedPermissions.Contains(permissionName);
        }

        // دالة مساعدة إضافية لمسح الكاش (نستدعيها عند تعديل الصلاحيات من شاشة الإدارة أو عند تسجيل الخروج)
        public static void ClearPermissionsCache()
        {
            HttpContext.Current.Session.Remove("UserPermissions");
        }
    }
}