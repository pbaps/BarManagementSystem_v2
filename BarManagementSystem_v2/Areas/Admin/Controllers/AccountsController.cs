using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services; // 💡 أضفنا هذا السطر للوصول لخدمة التدقيق
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class AccountsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==========================================
        // 1. عرض الدليل المحاسبي
        // ==========================================
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("System_Admin") && !PermissionHelper.HasPermission("Financials_View"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var accounts = db.Accounts.OrderBy(a => a.Code).ToList();
            return View(accounts);
        }

        // ==========================================
        // 2. شاشة إضافة حساب جديد
        // ==========================================
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            return View(new Account { IsTransactional = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Code,Name,IsTransactional")] Account account)
        {
            if (!PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                if (db.Accounts.Any(a => a.Code == account.Code))
                {
                    ModelState.AddModelError("Code", "رقم الدليل (كود الحساب) موجود مسبقاً، يرجى اختيار رقم آخر.");
                    return View(account);
                }

                db.Accounts.Add(account);
                db.SaveChanges();

                // 💡 تسجيل الحركة في سجل التدقيق (Audit Log)
                AuditService.LogAction("إضافة حساب مالي", "Accounts", $"تم إضافة حساب جديد للدليل المحاسبي: {account.Name} (كود: {account.Code})");

                TempData["SweetSuccess"] = "تمت إضافة الحساب إلى الدليل المحاسبي بنجاح.";
                return RedirectToAction("Index");
            }

            return View(account);
        }

        // ==========================================
        // 3. شاشة تعديل الحساب
        // ==========================================
        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            Account account = db.Accounts.Find(id);
            if (account == null) return HttpNotFound();

            return View(account);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,Code,Name,IsTransactional")] Account account)
        {
            if (!PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                if (db.Accounts.Any(a => a.Code == account.Code && a.Id != account.Id))
                {
                    ModelState.AddModelError("Code", "رقم الدليل (كود الحساب) مستخدم لحساب آخر.");
                    return View(account);
                }

                db.Entry(account).State = EntityState.Modified;
                db.SaveChanges();

                // 💡 تسجيل الحركة في سجل التدقيق (Audit Log)
                AuditService.LogAction("تعديل حساب مالي", "Accounts", $"تم تعديل بيانات الحساب المحاسبي: {account.Name} (كود: {account.Code})");

                TempData["SweetSuccess"] = "تم تحديث بيانات الحساب المحاسبي بنجاح.";
                return RedirectToAction("Index");
            }
            return View(account);
        }

        // ==========================================
        // 4. حذف الحساب (POST) مع حماية القيود
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            if (!PermissionHelper.HasPermission("System_Admin"))
                return Json(new { success = false, message = "لا تملك الصلاحية لحذف الحسابات." });

            var account = db.Accounts.Find(id);
            if (account == null) return Json(new { success = false, message = "الحساب غير موجود." });

            bool hasTransactions = db.JournalEntryDetails.Any(j => j.AccountId == id);
            if (hasTransactions)
            {
                return Json(new { success = false, message = "لا يمكن حذف هذا الحساب لوجود حركات مالية (قيود) مسجلة عليه في دفتر اليومية." });
            }

            bool isLinkedToBank = db.BankAccounts.Any(b => b.RelatedAccountId == id);
            bool isLinkedToFee = db.FeeTypes.Any(f => f.RevenueAccountId == id);
            if (isLinkedToBank || isLinkedToFee)
            {
                return Json(new { success = false, message = "لا يمكن حذف الحساب لأنه مربوط بإعدادات بنك أو بنوع رسوم في النظام." });
            }

            // نحتفظ بالبيانات قبل الحذف لنتمكن من تسجيلها في الـ Audit Log
            string deletedAccountInfo = $"{account.Name} (كود: {account.Code})";

            db.Accounts.Remove(account);
            db.SaveChanges();

            // 💡 تسجيل الحركة في سجل التدقيق (Audit Log)
            AuditService.LogAction("حذف حساب مالي", "Accounts", $"تم حذف الحساب من الدليل المحاسبي نهائياً: {deletedAccountInfo}");

            return Json(new { success = true, message = "تم حذف الحساب بنجاح من الدليل." });
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}