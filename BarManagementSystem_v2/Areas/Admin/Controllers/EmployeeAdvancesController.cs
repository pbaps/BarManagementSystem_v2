using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Models.HR;
using BarManagementSystem_v2.Services;
using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class EmployeeAdvancesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("Payroll_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            var advances = db.EmployeeAdvances.Include(a => a.Employee).OrderByDescending(a => a.RequestDate).ToList();
            return View(advances);
        }

        [HttpGet]
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("Payroll_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            ViewBag.EmployeeId = new SelectList(db.Employees.Where(e => e.Status == "على رأس عمله"), "Id", "FullName");
            ViewBag.BankAccounts = new SelectList(db.Accounts.Where(a => a.Code.StartsWith("11") && a.IsTransactional), "Id", "Name");
            return View(new EmployeeAdvance { RequestDate = DateTime.Now });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(EmployeeAdvance model, int BankAccountId)
        {
            if (!PermissionHelper.HasPermission("Payroll_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                // رصيد السلفة في البداية هو كامل المبلغ
                model.RemainingBalance = model.TotalAmount;
                db.EmployeeAdvances.Add(model);
                db.SaveChanges();

                // السحر المالي: صرف المبلغ من البنك للموظف
                using (var accService = new AccountingService(db))
                {
                    bool posted = accService.GenerateEntryForEmployeeAdvance(model.Id, BankAccountId, (int)Session["UserId"]);
                    if (!posted) TempData["SweetError"] = "تم تسجيل السلفة ولكن فشل توليد القيد المالي!";
                }

                AuditService.LogAction("صرف سلفة", "HR", $"تم صرف سلفة بقيمة {model.TotalAmount} للموظف رقم {model.EmployeeId}");
                TempData["SweetSuccess"] = "تم صرف السلفة وتوليد قيد الصرف المحاسبي بنجاح.";
                return RedirectToAction("Index");
            }

            ViewBag.EmployeeId = new SelectList(db.Employees.Where(e => e.Status == "على رأس عمله"), "Id", "FullName", model.EmployeeId);
            ViewBag.BankAccounts = new SelectList(db.Accounts.Where(a => a.Code.StartsWith("11") && a.IsTransactional), "Id", "Name");
            return View(model);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}