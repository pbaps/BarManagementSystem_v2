using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class LoanTypesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // دالة مساعدة لملء قائمة البنوك
        private void PopulateBankAccounts(object selectedAccount = null)
        {
            var bankAccounts = db.BankAccounts.Include(b => b.Currency)
                                .Where(b => b.IsActive)
                                .ToList()
                                .Select(b => new {
                                    Id = b.Id,
                                    DisplayText = $"{b.BankName} - {b.AccountName} ({b.Currency?.Symbol})"
                                });
            ViewBag.BankAccountForRepaymentId = new SelectList(bankAccounts, "Id", "DisplayText", selectedAccount);
        }

        // ==========================================
        // 1. عرض أنواع القروض
        // ==========================================
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var loanTypes = db.LoanTypes.Include(l => l.BankAccount.Currency).ToList();
            return View(loanTypes);
        }

        // ==========================================
        // 2. إضافة نوع قرض جديد
        // ==========================================
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            PopulateBankAccounts();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Id,Name,BankAccountForRepaymentId,MaxAmount,MaxInstallments,IsActive")] LoanType loanType)
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                db.LoanTypes.Add(loanType);
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم إضافة نوع القرض بنجاح.";
                return RedirectToAction("Index");
            }

            PopulateBankAccounts(loanType.BankAccountForRepaymentId);
            return View(loanType);
        }

        // ==========================================
        // 3. تعديل نوع قرض
        // ==========================================
        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            LoanType loanType = db.LoanTypes.Find(id);
            if (loanType == null) return HttpNotFound();

            PopulateBankAccounts(loanType.BankAccountForRepaymentId);
            return View(loanType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,Name,BankAccountForRepaymentId,MaxAmount,MaxInstallments,IsActive")] LoanType loanType)
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                db.Entry(loanType).State = EntityState.Modified;
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم تعديل نوع القرض بنجاح.";
                return RedirectToAction("Index");
            }
            PopulateBankAccounts(loanType.BankAccountForRepaymentId);
            return View(loanType);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}