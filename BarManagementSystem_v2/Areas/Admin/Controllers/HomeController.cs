using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Models;
using System.Linq;
using System.Data.Entity;
using System.Web.Mvc;
using BarManagementSystem_v2.Helpers;
using System.Collections.Generic;
using System;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class HomeController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            var viewModel = new AdminDashboardViewModel();
            var today = DateTime.Today;

            // =======================================================
            // 1. منطقك القديم (سجلات التدقيق والمستخدمين)
            // =======================================================
            if (PermissionHelper.HasPermission("Users"))
                viewModel.TotalUsersCount = db.Users.Count();
            else
                viewModel.TotalUsersCount = 0;

            if (PermissionHelper.HasPermission("AuditLogs"))
            {
                viewModel.RecentActivities = db.AuditLogs
                    .Include(a => a.User)
                    .OrderByDescending(a => a.Timestamp)
                    .Take(8)
                    .ToList();
            }
            else
            {
                viewModel.RecentActivities = new List<AuditLog>();
            }

            int currentUserId = (int?)Session["UserId"] ?? 0;
            var currentUser = db.Users.Include(u => u.UserType).FirstOrDefault(u => u.Id == currentUserId);
            ViewBag.UserRoleName = currentUser?.UserType?.NameArabic ?? "مستخدم";
            ViewBag.IsSuperAdmin = (currentUser != null && currentUser.UserType.NameEnglish == "Admin");

            // =======================================================
            // 2. المنطق الجديد (الإحصائيات الشاملة للنظام)
            // =======================================================

            // إحصائيات الأعضاء
            viewModel.TotalAdvocates = db.GraduateApplications.Count(a => a.ApplicationStatus != null && a.ApplicationStatus.Name == "محامي مزاول");
            viewModel.TotalTrainees = db.GraduateApplications.Count(a => a.ApplicationStatus != null && a.ApplicationStatus.Name == "متدرب مقيد");
            viewModel.SuspendedMembers = db.GraduateApplications.Count(a => a.ApplicationStatus != null && a.ApplicationStatus.Name == "موقوف");

            // المهام المعلقة (طلبات اليمين والأبحاث)
            viewModel.PendingOathRequests = db.OathRequests.Count(r => r.Status == "قيد المراجعة" || r.Status == "مقبول مبدئياً");
            viewModel.PendingResearches = db.LegalResearches.Count(r => r.Status == "قيد التقييم");

            // الإحصائيات المالية لليوم
            viewModel.TodayReceiptsCount = db.Receipts.Count(r => DbFunctions.TruncateTime(r.CreationDate) == today);


            using (var db = new BarManagementSystem_v2.Models.ApplicationDbContext())
            {
                int currentYear = DateTime.Now.Year;
                var setting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "LastYearStatusFlipped");

                int lastFlippedYear = setting != null ? int.Parse(setting.SettingValue) : (currentYear - 1);

                // إذا دخلنا سنة جديدة ولم يتم التحديث، أرسل إشارة للـ View
                ViewBag.NeedsRollover = (lastFlippedYear < currentYear);
            }
            // حساب إجمالي الإيرادات اليومية (بافتراض أن جدول الإيصالات يحوي حقل Amount)
            // إذا لم يكن لديك حقل Amount في Receipt، يمكنك تهميش هذا السطر:
            // viewModel.TodayRevenue = db.Receipts.Where(r => DbFunctions.TruncateTime(r.CreationDate) == today).Sum(r => (decimal?)r.Amount) ?? 0;

            return View(viewModel);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}