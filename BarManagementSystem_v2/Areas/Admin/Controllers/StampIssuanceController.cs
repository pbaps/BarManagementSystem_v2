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
    public class StampIssuanceController : BaseController
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // ============================================================
        // 1. واجهة الصرف النقدي المباشر (GET)
        // ============================================================
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("Stamps_Issue") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var availableBooks = db.StampBooks
                .Where(b => b.Status == "في المخزن")
                .OrderBy(b => b.StartSerial)
                .ToList();

            var contractors = db.StampContractors.Where(c => c.IsActive).ToList();

            var viewModel = new StampIssuanceViewModel
            {
                AvailableBooksList = availableBooks,
                ContractorsList = new SelectList(contractors, "Id", "Name")
            };

            return View(viewModel);
        }

        // ============================================================
        // 2. معالجة الصرف النقدي وإنشاء الإيصالات (POST)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(StampIssuanceViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Stamps_Issue") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (viewModel.SelectedBookIds == null || !viewModel.SelectedBookIds.Any())
            {
                TempData["SweetError"] = "يجب اختيار دفتر واحد على الأقل.";
                return RedirectToAction("Index");
            }

            var selectedBooks = db.StampBooks
                .Where(b => viewModel.SelectedBookIds.Contains(b.Id) && b.Status == "في المخزن")
                .ToList();

            if (selectedBooks.Count != viewModel.SelectedBookIds.Count)
            {
                TempData["SweetError"] = "خطأ: بعض الدفاتر المختارة لم تعد متاحة في المخزن (ربما تم صرفها للتو).";
                return RedirectToAction("Index");
            }

            var feeType = db.FeeTypes.FirstOrDefault(f => f.Name.Contains("طوابع"));
            if (feeType == null)
            {
                TempData["SweetError"] = "خطأ: لم يتم تعريف رسم باسم يشتمل على كلمة (طوابع) في أنواع الرسوم.";
                return RedirectToAction("Index");
            }

            decimal totalAmount = selectedBooks.Sum(b => b.Quantity * b.ValuePerStamp);

            int employeeId = 1;
            if (Session["UserId"] != null && int.TryParse(Session["UserId"].ToString(), out int parsedId))
            {
                employeeId = parsedId;
            }
            string employeeName = Session["FullName"] as string ?? "System";

            int createdReceiptId = 0;
            string contractorName = "";

            try
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        var contractor = db.StampContractors.Find(viewModel.SelectedContractorId);
                        contractorName = contractor?.Name ?? "متعهد غير معروف";

                        // 1. إنشاء القسيمة (Payment Voucher)
                        var voucher = new PaymentVoucher
                        {
                            GraduateApplicationId = null,
                            PaymentMethod = "نقدي",
                            IssueDate = DateTime.Now,
                            ExpiryDate = DateTime.Now,
                            Status = "مسدد",
                            TotalAmount = totalAmount,
                            IssuedByUserId = employeeId,
                            IssuedByUserName = employeeName,
                            VoucherDetails = new List<VoucherDetail>()
                        };

                        foreach (var book in selectedBooks)
                        {
                            voucher.VoucherDetails.Add(new VoucherDetail
                            {
                                FeeTypeId = feeType.Id,
                                Amount = book.Quantity * book.ValuePerStamp,
                                BankAccountId = feeType.BankAccountId,
                                // 💡 التعديل هنا: إضافة اسم المتعهد وصفته للبيان المحاسبي
                                Description = $"مبيعات طوابع للمتعهد ({contractorName}) - دفتر من {book.StartSerial} إلى {book.EndSerial}"
                            });
                        }

                        db.PaymentVouchers.Add(voucher);
                        db.SaveChanges(); // فحص صحة بيانات القسيمة

                        // 2. إنشاء الإيصال (Receipt)
                        var currentYearRecord = db.FiscalYears.FirstOrDefault(y => y.IsCurrent && !y.IsClosed);
                        if (currentYearRecord == null)
                        {
                            transaction.Rollback();
                            TempData["SweetError"] = "لا توجد سنة مالية مفتوحة ومفعلة حالياً في النظام.";
                            return RedirectToAction("Index");
                        }

                        int year = currentYearRecord.StartDate.Year;
                        int lastSeq = db.Receipts.Where(r => r.Year == year).Max(r => (int?)r.SequenceNumber) ?? 0;

                        var receipt = new Receipt
                        {
                            Id = voucher.Id,
                            BankPaymentDate = DateTime.Now,
                            // 💡 التعديل هنا: توضيح نوع الدفعة واسم المتعهد في سند القبض
                            BankReceiptNumber = $"نقدي طوابع - {contractorName}",
                            CreationDate = DateTime.Now,
                            IssuedByUserId = employeeId,
                            IssuedByUserName = employeeName,
                            Year = year,
                            SequenceNumber = lastSeq + 1
                        };
                        db.Receipts.Add(receipt);

                        // 3. صرف الدفاتر
                        foreach (var book in selectedBooks)
                        {
                            db.StampBookIssuances.Add(new StampBookIssuance
                            {
                                ContractorId = viewModel.SelectedContractorId,
                                StampBookId = book.Id,
                                PaymentVoucherId = voucher.Id,
                                IssuanceDate = DateTime.Now
                            });

                            book.Status = "مع المتعهد";
                            db.Entry(book).State = EntityState.Modified;

                            db.Database.ExecuteSqlCommand(
                                "UPDATE Stamp SET Status = N'مع المتعهد', ContractorId = {0} WHERE StampBookId = {1}",
                                viewModel.SelectedContractorId, book.Id
                            );
                        }

                        db.SaveChanges();
                        transaction.Commit();
                        createdReceiptId = receipt.Id;

                        AuditService.LogAction("صرف دفاتر", "StampIssuance", $"تم صرف {selectedBooks.Count} دفاتر للمتعهد {contractorName}");
                    }
                    catch (Exception)
                    {
                        transaction.Rollback();
                        throw;
                    }
 
                }
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException dbEx)
            {
                var errorMessages = dbEx.EntityValidationErrors
                    .SelectMany(x => x.ValidationErrors)
                    .Select(x => $"الحقل ({x.PropertyName}): {x.ErrorMessage}");

                string fullError = string.Join(" | ", errorMessages).Replace("'", "").Replace("\"", "").Replace("\r", " ").Replace("\n", " ");
                TempData["SweetError"] = "خطأ في البيانات المطلوبة يمنع الحفظ: " + fullError;
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
                if (ex.InnerException != null) msg += " -> " + ex.InnerException.Message;
                if (ex.InnerException?.InnerException != null) msg += " -> " + ex.InnerException.InnerException.Message;

                msg = msg.Replace("'", "").Replace("\"", "").Replace("\r", " ").Replace("\n", " ");
                TempData["SweetError"] = "حدث خطأ برمجي/قاعدة بيانات: " + msg;
                return RedirectToAction("Index");
            }

            // 4. إنشاء القيد المحاسبي آلياً
            if (createdReceiptId > 0)
            {
                try
                {
                    using (var accService = new AccountingService())
                    {
                        bool isEntryCreated = accService.GenerateEntryForReceipt(createdReceiptId);
                        if (isEntryCreated)
                            TempData["SweetSuccess"] = $"تم استلام المبلغ وصرف الدفاتر وترحيل القيد بنجاح.";
                        else
                            TempData["SweetSuccess"] = "تم صرف الدفاتر بنجاح، ولكن يرجى تدقيق القيد المحاسبي لاحقاً.";
                    }
                }
                catch (Exception ex)
                {
                    string safeMsg = ex.Message.Replace("'", "").Replace("\"", "");
                    TempData["SweetSuccess"] = "تم صرف الدفاتر بنجاح، لكن واجه النظام مشكلة في ترحيل القيد: " + safeMsg;
                }

                return RedirectToAction("PrintIssuanceReceipt", new { id = createdReceiptId });
            }

            return RedirectToAction("Index");
        }

        // ============================================================
        // 3. طباعة إيصال القبض المالي
        // ============================================================
        public ActionResult PrintIssuanceReceipt(int? id)
        {
            if (!PermissionHelper.HasPermission("Stamps_Issue") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var receipt = db.Receipts
                .Include(r => r.PaymentVoucher.VoucherDetails.Select(d => d.FeeType.BankAccount.Currency))
                .FirstOrDefault(r => r.Id == id);

            if (receipt == null || receipt.PaymentVoucher == null) return HttpNotFound();

            var voucher = receipt.PaymentVoucher;
            var currencySymbol = voucher.VoucherDetails.FirstOrDefault()?.FeeType?.BankAccount?.Currency?.Symbol ?? "₪";

            var issuance = db.StampBookIssuances
                .Include(i => i.Contractor)
                .FirstOrDefault(i => i.PaymentVoucherId == voucher.Id);

            var viewModel = new StampIssuanceReceiptViewModel
            {
                ReceiptId = receipt.Id,
                ReceiptFullNumber = $"{receipt.SequenceNumber}/{receipt.Year}",
                PaymentDate = receipt.BankPaymentDate,
                ContractorName = issuance?.Contractor?.Name ?? "متعهد طوابع",
                IssuedByUserName = receipt.IssuedByUserName,
                TotalAmount = voucher.TotalAmount,
                CurrencySymbol = currencySymbol,
                TotalAmountInWords = TafqeetHelper.ConvertToArabic(voucher.TotalAmount, currencySymbol),
                Details = voucher.VoucherDetails.Select(d => new StampIssuanceReceiptDetail
                {
                    Description = d.Description,
                    Amount = d.Amount
                }).ToList()
            };

            return View(viewModel);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}