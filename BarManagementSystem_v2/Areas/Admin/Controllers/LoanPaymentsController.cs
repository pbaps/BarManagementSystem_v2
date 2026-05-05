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
    public class LoanPaymentsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        private int GetCurrentUserId()
        {
            if (Session["UserId"] == null) return -1;
            return (int)Session["UserId"];
        }

        // ==========================================
        // 1. الفهرس: البحث عن المحامين الذين لديهم قروض
        // ==========================================
        public ActionResult Index(string searchString)
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            // 💡 التعديل هنا: جلب المحامين بطريقة ذكية لا تعتمد على Navigation Property مفقودة
            var activeLoanLawyerIds = db.LoanApplications.Where(l => l.IsDisbursed).Select(l => l.LawyerId).Distinct();

            var query = db.GraduateApplications
                .Include(g => g.ApplicationStatus)
                .Where(g => activeLoanLawyerIds.Contains(g.Id));

            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(l => l.ArabicName.Contains(searchString) ||
                                         l.MembershipId == searchString ||
                                         l.NationalIdNumber == searchString);
            }

            ViewBag.SearchString = searchString;
            return View(query.OrderBy(l => l.ArabicName).Take(50).ToList());
        }

        // ==========================================
        // 2. عرض سجل أقساط المحامي
        // ==========================================
        public ActionResult LawyerInstallments(int? id)
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var lawyer = db.GraduateApplications.Find(id);
            if (lawyer == null) return HttpNotFound();

            var installments = db.LoanInstallments
                .Include(i => i.LoanApplication)
                .Include(i => i.LoanApplication.LoanType)
                .Include(i => i.PaymentVoucher)
                .Include(i => i.Receipt)
                .Where(i => i.LoanApplication.LawyerId == id && i.LoanApplication.IsDisbursed)
                .OrderBy(i => i.DueDate)
                .ToList();

            ViewBag.Lawyer = lawyer;
            return View(installments);
        }

        // ==========================================
        // 3. شاشة السداد (إنشاء إيصال القسط) - GET
        // ==========================================
        public ActionResult CreateReceipt(int? id)
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var installment = db.LoanInstallments
                .Include(i => i.LoanApplication.Lawyer)
                .Include(i => i.LoanApplication.LoanType)
                .Include(i => i.PaymentVoucher)
                .FirstOrDefault(i => i.Id == id);

            if (installment == null) return HttpNotFound();

            if (installment.IsPaid)
            {
                TempData["SweetError"] = "هذا القسط تم سداده مسبقاً.";
                return RedirectToAction("LawyerInstallments", new { id = installment.LoanApplication.LawyerId });
            }

            var viewModel = new CreateLoanReceiptViewModel
            {
                InstallmentId = installment.Id,
                LawyerName = installment.LoanApplication.Lawyer.ArabicName,
                Amount = installment.Amount,
                VoucherId = installment.PaymentVoucherId ?? 0,
                BankPaymentDate = DateTime.Now,
                Description = $"سداد قسط قرض {installment.LoanApplication.LoanType.Name} - قسط رقم {installment.InstallmentNumber}"
            };

            return View(viewModel);
        }

        // ==========================================
        // 4. تنفيذ السداد (إنشاء الإيصال والقيد) - POST
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateReceipt(CreateLoanReceiptViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            int currentUserId = GetCurrentUserId();
            string currentUserName = Session["FullName"] as string ?? "System";

            var installment = db.LoanInstallments
                .Include(i => i.LoanApplication)
                .Include(i => i.PaymentVoucher)
                .FirstOrDefault(i => i.Id == viewModel.InstallmentId);

            if (installment == null) return HttpNotFound();

            if (installment.IsPaid)
            {
                TempData["SweetError"] = "تم سداد هذا القسط بالفعل.";
                return RedirectToAction("LawyerInstallments", new { id = installment.LoanApplication.LawyerId });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // 1. تحديث القسيمة الموجودة
                    int paymentVoucherIdToUse = installment.PaymentVoucherId.Value;
                    var existingVoucher = db.PaymentVouchers.Find(paymentVoucherIdToUse);
                    if (existingVoucher != null)
                    {
                        existingVoucher.Status = "مسدد";
                        existingVoucher.PaymentMethod = "إيداع بنكي";
                        db.Entry(existingVoucher).State = EntityState.Modified;
                    }

                    // 2. إنشاء الإيصال المالي
                    int currentYear = viewModel.BankPaymentDate.Year;
                    var maxSeq = db.Receipts.Where(r => r.Year == currentYear).Select(r => (int?)r.SequenceNumber).Max();
                    int lastSeq = maxSeq ?? 0;

                    var receipt = new Receipt
                    {
                        Id = paymentVoucherIdToUse,
                        Year = currentYear,
                        SequenceNumber = lastSeq + 1,
                        BankPaymentDate = viewModel.BankPaymentDate,
                        BankReceiptNumber = viewModel.BankReceiptNumber,
                        CreationDate = DateTime.Now,
                        IssuedByUserId = currentUserId,
                        IssuedByUserName = currentUserName
                    };
                    db.Receipts.Add(receipt);
                    db.SaveChanges(); // حفظ مؤقت لاستخدام الـ ID

                    // 3. تحديث القسط ليكون مدفوعاً
                    installment.IsPaid = true;
                    installment.Status = "مدفوع";
                    installment.ReceiptId = receipt.Id;
                    db.Entry(installment).State = EntityState.Modified;

                    // 💡 السحر المحاسبي: تسجيل السداد في صندوق المحامي
                    db.AdvocateLedgers.Add(new AdvocateLedger
                    {
                        AdvocateId = installment.LoanApplication.LawyerId,
                        TransactionDate = viewModel.BankPaymentDate,
                        TransactionType = "تسديد قسط",
                        Debit = 0,
                        Credit = installment.Amount, // (له/سداد)
                        Description = $"تسديد قسط القرض رقم {installment.InstallmentNumber}. (رقم السند: {receipt.SequenceNumber}/{currentYear})",
                        ReferenceNumber = receipt.Id.ToString(),
                        CreatedBy = currentUserName
                    });

                    db.SaveChanges(); // حفظ القسط والصندوق

                    // 4. الترحيل المحاسبي
                    bool entryCreated = false;
                    using (var accService = new AccountingService(db))
                    {
                        entryCreated = accService.GenerateEntryForLoanRepayment(receipt.Id, installment.LoanApplication.LoanTypeId, currentUserId);
                    }

                    if (!entryCreated) throw new Exception("فشل في توليد القيد المحاسبي للسداد.");

                    transaction.Commit();
                    AuditService.LogAction("سداد قسط قرض", "LoanPayments", $"تم سداد القسط #{installment.InstallmentNumber} للمحامي ID {installment.LoanApplication.LawyerId}");

                    TempData["SweetSuccess"] = $"تم سداد القسط بنجاح وتوليد القيد المحاسبي. (رقم الإيصال: {receipt.SequenceNumber})";
                    return RedirectToAction("LawyerInstallments", new { id = installment.LoanApplication.LawyerId });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["SweetError"] = "حدث خطأ أثناء المعالجة: " + ex.Message;
                    viewModel.LawyerName = db.GraduateApplications.Find(installment.LoanApplication.LawyerId)?.ArabicName;
                    return View(viewModel);
                }
            }
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}