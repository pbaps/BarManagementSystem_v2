using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System;
using System.Linq;
using System.Net;
using System.Data.Entity;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class AdvocateLedgerController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. عرض كشف حساب المحامي
        public ActionResult Index(int? advocateId)
        {
            if (!PermissionHelper.HasPermission("Financials_View") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (advocateId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            // 💡 التعديل هنا: استخدام الجدول الشامل
            var advocate = db.GraduateApplications.Find(advocateId);
            if (advocate == null) return HttpNotFound();

            var transactions = db.AdvocateLedgers
                                 .Where(l => l.AdvocateId == advocateId)
                                 .OrderBy(l => l.TransactionDate)
                                 .ToList();

            decimal totalDebit = transactions.Sum(t => t.Debit);
            decimal totalCredit = transactions.Sum(t => t.Credit);
            decimal currentBalance = totalCredit - totalDebit;

            ViewBag.Advocate = advocate;
            ViewBag.TotalDebit = totalDebit;
            ViewBag.TotalCredit = totalCredit;
            ViewBag.CurrentBalance = currentBalance;

            return View(transactions);
        }

        // 2. إصدار وطباعة براءة الذمة
        public ActionResult PrintClearance(int? advocateId)
        {
            if (!PermissionHelper.HasPermission("Financials_View") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (advocateId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            // 💡 التعديل هنا أيضاً
            var advocate = db.GraduateApplications.Find(advocateId);
            if (advocate == null) return HttpNotFound();

            decimal totalDebit = db.AdvocateLedgers.Where(l => l.AdvocateId == advocateId).Select(l => l.Debit).DefaultIfEmpty(0).Sum();
            decimal totalCredit = db.AdvocateLedgers.Where(l => l.AdvocateId == advocateId).Select(l => l.Credit).DefaultIfEmpty(0).Sum();
            decimal balance = totalCredit - totalDebit;

            if (balance < 0)
            {
                TempData["SweetError"] = $"لا يمكن إصدار براءة ذمة. المحامي عليه ذمم مالية بقيمة {Math.Abs(balance)} دينار.";
                return RedirectToAction("Index", new { advocateId = advocateId });
            }

            ViewBag.IssueDate = DateTime.Now;
            return View(advocate);
        }


        // ==========================================
        // 0. شاشة البحث عن صندوق محامي
        // ==========================================
        [HttpGet]
        public ActionResult Search()
        {
            if (!PermissionHelper.HasPermission("AdvocateLedger_View") && !PermissionHelper.HasPermission("Financials_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            // جلب قائمة بأسماء الخريجين/المحامين مع أرقام هوياتهم لتسهيل البحث
            var advocates = db.GraduateApplications
                              .Select(a => new {
                                  Id = a.Id,
                                  DisplayText = a.ArabicName + " (هوية: " + a.NationalIdNumber + ")"
                              }).ToList();

            ViewBag.AdvocateId = new SelectList(advocates, "Id", "DisplayText");
            return View();
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}