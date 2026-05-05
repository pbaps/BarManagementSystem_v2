using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class ExpenseVouchersController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("Financials_View")) return RedirectToAction("AccessDenied", "AdminLogin");

            var vouchers = db.ExpenseVouchers.Include(e => e.PaymentAccount)
                             .OrderByDescending(e => e.VoucherDate).Take(100).ToList();
            return View(vouchers);
        }

        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("Financials_Add")) return RedirectToAction("AccessDenied", "AdminLogin");

            // جلب حسابات الدفع (الصناديق والبنوك التي تبدأ بـ 11)
            ViewBag.PaymentAccounts = new SelectList(db.Accounts.Where(a => a.Code.StartsWith("11") && a.IsTransactional), "Id", "Name");

            // جلب جميع الحسابات (لاختيار المصروف)
            ViewBag.ExpenseAccounts = new SelectList(db.Accounts.Where(a => a.IsTransactional).OrderBy(a => a.Code).Select(a => new { a.Id, Name = a.Code + " - " + a.Name }), "Id", "Name");

            return View(new CreateExpenseVoucherViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(CreateExpenseVoucherViewModel model)
        {
            if (!PermissionHelper.HasPermission("Financials_Add")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                var validDetails = model.Details.Where(d => d.AccountId > 0 && d.Amount > 0).ToList();
                if (!validDetails.Any())
                {
                    TempData["SweetError"] = "يجب إدخال حساب مصروف واحد على الأقل وبقيمة أكبر من صفر.";
                }
                else
                {
                    using (var transaction = db.Database.BeginTransaction())
                    {
                        try
                        {
                            int currentYear = DateTime.Now.Year;
                            int nextSeq = (db.ExpenseVouchers.Count()) + 1;

                            var voucher = new ExpenseVoucher
                            {
                                VoucherNumber = $"EX-{currentYear}-{nextSeq.ToString("D4")}",
                                VoucherDate = model.VoucherDate,
                                BeneficiaryName = model.BeneficiaryName,
                                PaymentMethod = model.PaymentMethod,
                                ReferenceNumber = model.ReferenceNumber,
                                PaymentAccountId = model.PaymentAccountId,
                                Notes = model.Notes,
                                TotalAmount = validDetails.Sum(d => d.Amount)
                            };

                            foreach (var d in validDetails)
                            {
                                voucher.Details.Add(new ExpenseVoucherDetail
                                {
                                    AccountId = d.AccountId,
                                    Amount = d.Amount,
                                    Description = string.IsNullOrEmpty(d.Description) ? model.Notes : d.Description
                                });
                            }

                            db.ExpenseVouchers.Add(voucher);
                            db.SaveChanges();

                            // السحر المحاسبي: ترحيل القيد آلياً
                            using (var accService = new AccountingService(db))
                            {
                                bool posted = accService.GenerateEntryForExpense(voucher.Id, (int)Session["UserId"]);
                                if (!posted) throw new Exception("فشل توليد القيد المحاسبي لسند الصرف.");
                            }

                            transaction.Commit();
                            AuditService.LogAction("صرف مالي", "ExpenseVouchers", $"تم إصدار سند صرف رقم {voucher.VoucherNumber} بقيمة {voucher.TotalAmount}");

                            TempData["SweetSuccess"] = "تم إصدار سند الصرف وترحيل القيد المحاسبي بنجاح.";
                            return RedirectToAction("Details", new { id = voucher.Id });
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            TempData["SweetError"] = "خطأ أثناء الحفظ: " + ex.Message;
                        }
                    }
                }
            }

            ViewBag.PaymentAccounts = new SelectList(db.Accounts.Where(a => a.Code.StartsWith("11") && a.IsTransactional), "Id", "Name", model.PaymentAccountId);
            ViewBag.ExpenseAccounts = new SelectList(db.Accounts.Where(a => a.IsTransactional).OrderBy(a => a.Code).Select(a => new { a.Id, Name = a.Code + " - " + a.Name }), "Id", "Name");
            return View(model);
        }

        // طباعة السند
        public ActionResult Details(int? id)
        {
            if (!PermissionHelper.HasPermission("Financials_View")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var voucher = db.ExpenseVouchers.Include(e => e.PaymentAccount).Include(e => e.Details.Select(d => d.Account)).FirstOrDefault(e => e.Id == id);
            if (voucher == null) return HttpNotFound();

            ViewBag.AmountInWords = TafqeetHelper.ConvertToArabic(voucher.TotalAmount, "₪");
            return View(voucher);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}