using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    public class FeeTypesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. عرض قائمة الرسوم
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("SystemSettings_View")) return RedirectToAction("AccessDenied", "AdminLogin");

            // جلب الرسوم مع بيانات البنك والعملة وحساب الإيراد
            var feeTypes = db.FeeTypes
                .Include(f => f.BankAccount.Currency)
                .Include(f => f.RevenueAccount)
                .OrderByDescending(f => f.IsActive)
                .ThenBy(f => f.Name)
                .ToList();

            return View(feeTypes);
        }

        // 2. شاشة إضافة رسم جديد (GET)
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("SystemSettings_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            PopulateDropDowns();
            return View(new FeeType { IsActive = true, DefaultAmount = 0 });
        }

        // 3. حفظ الرسم الجديد (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(FeeType feeType)
        {
            if (!PermissionHelper.HasPermission("SystemSettings_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                db.FeeTypes.Add(feeType);
                db.SaveChanges();
                AuditService.LogAction("Add Fee Type", "FeeTypes", $"Added new fee type: {feeType.Name} with amount {feeType.DefaultAmount}");
                TempData["SuccessMessage"] = "تمت إضافة نوع الرسم وربطه بالحساب البنكي بنجاح.";
                return RedirectToAction("Index");
            }

            PopulateDropDowns(feeType.BankAccountId, feeType.RevenueAccountId);
            return View(feeType);
        }

        // 4. شاشة التعديل (GET)
        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("SystemSettings_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var feeType = db.FeeTypes.Find(id);
            if (feeType == null) return HttpNotFound();

            PopulateDropDowns(feeType.BankAccountId, feeType.RevenueAccountId);
            return View(feeType);
        }

        // 5. حفظ التعديل (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(FeeType feeType)
        {
            if (!PermissionHelper.HasPermission("SystemSettings_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                db.Entry(feeType).State = EntityState.Modified;
                db.SaveChanges();
                AuditService.LogAction("Edit Fee Type", "FeeTypes", $"Updated fee type ID: {feeType.Id} ({feeType.Name})");
                TempData["SuccessMessage"] = "تم تعديل بيانات الرسم بنجاح.";
                return RedirectToAction("Index");
            }
            PopulateDropDowns(feeType.BankAccountId, feeType.RevenueAccountId);
            return View(feeType);
        }

        // ==========================================================
        // دالة مساعدة لتجهيز القوائم المنسدلة (البنوك والإيرادات)
        // ==========================================================
        private void PopulateDropDowns(int? selectedBank = null, int? selectedRev = null)
        {
            // دمج تفاصيل البنك في سطر واحد ليسهل على المحاسب اختياره
            var banks = db.BankAccounts.Include(b => b.Currency).Where(b => b.IsActive).ToList().Select(b => new {
                Id = b.Id,
                DisplayText = $"{b.BankName} - ح/ {b.AccountNumber} | أيبان: {b.Iban ?? "غير مدخل"} ({b.Currency?.Name})"
            });
            ViewBag.BankAccountId = new SelectList(banks, "Id", "DisplayText", selectedBank);

            // جلب حسابات الإيرادات (تبدأ برقم 4)
            var revAccounts = db.Accounts.Where(a => a.Code.StartsWith("4") && a.IsTransactional).ToList();
            ViewBag.RevenueAccountId = new SelectList(revAccounts, "Id", "Name", selectedRev);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}