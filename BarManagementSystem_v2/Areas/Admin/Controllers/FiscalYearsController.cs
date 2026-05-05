using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class FiscalYearsController : BaseController
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // عرض السنوات المالية
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("SystemSettings_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var years = db.FiscalYears.OrderByDescending(y => y.StartDate).ToList();
            return View(years);
        }

        // إضافة سنة مالية جديدة
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(string Name, DateTime StartDate, DateTime EndDate)
        {
            if (!PermissionHelper.HasPermission("SystemSettings_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (StartDate >= EndDate)
            {
                TempData["SweetError"] = "تاريخ البداية يجب أن يكون قبل تاريخ النهاية.";
                return RedirectToAction("Index");
            }

            if (db.FiscalYears.Any(y => y.Name == Name))
            {
                TempData["SweetError"] = "يوجد سنة مالية بهذا الاسم مسبقاً.";
                return RedirectToAction("Index");
            }

            var year = new FiscalYear
            {
                Name = Name,
                StartDate = StartDate,
                EndDate = EndDate,
                IsCurrent = false, // لا تتفعل تلقائياً
                IsClosed = false,
                CreationDate = DateTime.Now,
                CreatedByUserId = Session["UserId"]?.ToString()
            };

            db.FiscalYears.Add(year);
            db.SaveChanges();

            TempData["SweetSuccess"] = "تم إضافة السنة المالية بنجاح.";
            return RedirectToAction("Index");
        }

        // تفعيل سنة مالية لتصبح هي "الحالية"
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SetCurrent(int id)
        {
            if (!PermissionHelper.HasPermission("SystemSettings_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var selectedYear = db.FiscalYears.Find(id);
            if (selectedYear == null) return HttpNotFound();

            if (selectedYear.IsClosed)
            {
                TempData["SweetError"] = "لا يمكن تفعيل سنة مالية مغلقة.";
                return RedirectToAction("Index");
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // إيقاف تفعيل جميع السنوات الأخرى
                    var allYears = db.FiscalYears.Where(y => y.IsCurrent).ToList();
                    foreach (var y in allYears)
                    {
                        y.IsCurrent = false;
                        db.Entry(y).State = EntityState.Modified;
                    }

                    // تفعيل السنة المطلوبة
                    selectedYear.IsCurrent = true;
                    db.Entry(selectedYear).State = EntityState.Modified;

                    db.SaveChanges();
                    transaction.Commit();
                    TempData["SweetSuccess"] = $"تم تفعيل السنة المالية ({selectedYear.Name}) لتصبح هي السنة الافتراضية للنظام.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["SweetError"] = "حدث خطأ أثناء التفعيل: " + ex.Message;
                }
            }

            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}