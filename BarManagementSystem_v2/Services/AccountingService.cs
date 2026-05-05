using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace BarManagementSystem_v2.Services
{
    public class AccountingService : IDisposable
    {
        private readonly ApplicationDbContext db;
        private static readonly object _entryLock = new object();
        private readonly bool _ownsDbContext;

        public AccountingService()
        {
            db = new ApplicationDbContext();
            _ownsDbContext = true; // الخدمة هي من أنشأت الاتصال، إذن هي من تغلقه
        }

        public AccountingService(ApplicationDbContext context)
        {
            db = context;
            _ownsDbContext = false; // الاتصال قادم من المتحكم الخارجي، إذن لا تلمسه ولا تغلقه!
        }

        // دالة توليد رقم تسلسلي للقيد بشكل آمن
        private string GetNextEntryNumber()
        {
            lock (_entryLock)
            {
                var lastEntry = db.JournalEntries
                                  .OrderByDescending(j => j.Id)
                                  .FirstOrDefault();

                if (lastEntry != null && long.TryParse(lastEntry.EntryNumber, out long lastNo))
                {
                    return (lastNo + 1).ToString();
                }
                return "1000"; // بداية الترقيم
            }
        }

        // دالة إنشاء القيد المحاسبي المزدوج عند السداد
        // دالة إنشاء القيد المحاسبي المزدوج عند السداد
        public bool GenerateEntryForReceipt(int receiptId)
        {
            try
            {
                var receipt = db.Receipts
                    .Include(r => r.PaymentVoucher.VoucherDetails.Select(d => d.FeeType.RevenueAccount))
                    .Include(r => r.PaymentVoucher.VoucherDetails.Select(d => d.BankAccount.RelatedAccount))
                    .Include(r => r.PaymentVoucher.GraduateApplication)
                    .FirstOrDefault(r => r.Id == receiptId);

                if (receipt == null) return false;

                // التحقق من عدم وجود قيد مسبق لنفس الإيصال لمنع التكرار
                if (db.JournalEntries.Any(j => j.SourceModule == "Receipts" && j.SourceId == receiptId))
                    return true;

                int debitAccountId;
                string paymentMethod = receipt.PaymentVoucher.PaymentMethod;

                // 1. تحديد حساب الطرف المدين (الصندوق أو البنك)
                if (paymentMethod == "نقدي")
                {
                    // جلب حساب الصندوق (نفترض أن الكود يبدأ بـ 1101)
                    var mainBox = db.Accounts.FirstOrDefault(a => a.Code.StartsWith("1101"));
                    if (mainBox == null) throw new Exception("حساب الصندوق الرئيسي غير موجود في الدليل.");
                    debitAccountId = mainBox.Id;
                }
                else
                {
                    // الدفع البنكي: جلب حساب البنك المرتبط بالرسم
                    var bankAcc = receipt.PaymentVoucher.VoucherDetails.FirstOrDefault()?.BankAccount?.RelatedAccount;
                    if (bankAcc == null) throw new Exception("لا يوجد حساب محاسبي مرتبط بهذا البنك.");
                    debitAccountId = bankAcc.Id;
                }



 

 
                // 💡 التعديل الذكي لتحديد اسم الدافع في القيد المحاسبي بشكل آمن 💡
                string payerName = receipt.PaymentVoucher.GraduateApplication?.ArabicName;

                if (string.IsNullOrEmpty(payerName))
                {
                    // 1. فحص ما إذا كان الدافع متعهد طوابع (تم تصحيح علامة == هنا)
                    var stampIssuance = db.StampBookIssuances.Include(i => i.Contractor)
                                          .FirstOrDefault(i => i.PaymentVoucherId == receipt.PaymentVoucher.Id);

                    if (stampIssuance != null && stampIssuance.Contractor != null)
                    {
                        payerName = "المتعهد/ " + stampIssuance.Contractor.Name;
                    }
                    else
                    {
                        // 2. حالة عامة (للمواطنين والمراجعين في التصديقات وغيرها)
                        payerName = receipt.PaymentVoucher.CheckNumber ?? "مواطن / مراجع خارجي";
                    }
                }
                /////////////////////////////////////
                // 2. إنشاء رأس القيد (Header)
                var entry = new JournalEntry
                {
                    EntryNumber = GetNextEntryNumber(),
                    EntryDate = receipt.BankPaymentDate,

                    ReferenceNumber = receipt.BankReceiptNumber ?? receipt.ReceiptNumber,

                    // 💡 استخدام الاسم الذكي الذي حددناه بالأعلى
                    Description = $"سند قبض رقم {receipt.SequenceNumber} - {payerName}",

                    SourceModule = "Receipts",
                    SourceId = receiptId,
                    PostedDate = DateTime.Now,
                    JournalEntryDetails = new List<JournalEntryDetail>()
                };

                decimal totalAmount = 0;

                // 3. إنشاء تفاصيل القيد للطرف الدائن (الإيرادات)
                foreach (var detail in receipt.PaymentVoucher.VoucherDetails)
                {
                    totalAmount += detail.Amount;

                    // جلب حساب الإيراد المرتبط بنوع الرسم
                    int? creditAccountId = detail.FeeType?.RevenueAccountId;

                    if (creditAccountId == null)
                    {
                        var fallbackAcc = db.Accounts.FirstOrDefault(a => a.Code.StartsWith("4")); // حساب إيرادات عام
                        if (fallbackAcc == null) throw new Exception($"نوع الرسم '{detail.FeeType?.Name}' غير مربوط بحساب إيراد.");
                        creditAccountId = fallbackAcc.Id;
                    }

                    entry.JournalEntryDetails.Add(new JournalEntryDetail
                    {
                        AccountId = creditAccountId.Value,
                        Debit = 0,
                        Credit = detail.Amount,
                        Description = detail.Description ?? detail.FeeType?.Name
                    });
                }

                // 4. إنشاء تفاصيل القيد للطرف المدين (الصندوق / البنك)
                entry.JournalEntryDetails.Add(new JournalEntryDetail
                {
                    AccountId = debitAccountId,
                    Debit = totalAmount,
                    Credit = 0,
                    Description = "تحصيل سند قبض"
                });

                entry.TotalDebit = totalAmount;
                entry.TotalCredit = totalAmount;

                // التأكد من توازن القيد
                if (entry.TotalDebit != entry.TotalCredit)
                    throw new Exception("خطأ محاسبي: القيد غير متزن!");

                db.JournalEntries.Add(entry);
                db.SaveChanges();
                return true;
            }
            catch (Exception ex)
            {
                // يمكن هنا إضافة نظام تسجيل الأخطاء (Logging)
                throw new Exception($"فشل توليد القيد المحاسبي: {ex.Message}");
            }
        }
        // ====================================================================
        // 1. قيد صرف القرض للمحامي (Disbursement)
        // من حـ/ ذمم قروض محامين (مدين) ---- إلى حـ/ البنك الممول للقرض (دائن)
        // ====================================================================
        public bool GenerateEntryForLoanDisbursement(int loanId, int userId)
        {
            try
            {
                var loan = db.LoanApplications.Include(l => l.Lawyer).Include(l => l.LoanType.BankAccount).FirstOrDefault(l => l.Id == loanId);
                if (loan == null) return false;

                // التحقق من عدم التكرار
                if (db.JournalEntries.Any(j => j.SourceModule == "LoanDisbursement" && j.SourceId == loanId))
                    return true;

                // حساب البنك (الدائن)
                int creditAccountId = loan.LoanType.BankAccount?.RelatedAccountId ?? 0;
                if (creditAccountId == 0) throw new Exception("حساب البنك المرتبط بنوع القرض غير معرف في الدليل المالي.");

                // حساب سلف وقروض المحامين (المدين) - نفترض أنه يبدأ بـ 12 (ذمم مدينة)
                var receivablesAcc = db.Accounts.FirstOrDefault(a => a.Name.Contains("قروض") || a.Name.Contains("سلف"));
                if (receivablesAcc == null) throw new Exception("حساب ذمم/قروض المحامين غير موجود في الدليل المحاسبي.");

                var entry = new JournalEntry
                {
                    EntryNumber = GetNextEntryNumber(),
                    EntryDate = loan.DisbursementDate ?? DateTime.Now,
                    ReferenceNumber = $"Loan-{loan.Id}",
                    Description = $"صرف {loan.LoanType.Name} للمحامي {loan.Lawyer.ArabicName}",
                    SourceModule = "LoanDisbursement",
                    SourceId = loan.Id,
                    PostedDate = DateTime.Now,
                    JournalEntryDetails = new List<JournalEntryDetail>()
                };

                // الطرف المدين (ذمم القروض)
                entry.JournalEntryDetails.Add(new JournalEntryDetail { AccountId = receivablesAcc.Id, Debit = loan.Amount, Credit = 0, Description = entry.Description });

                // الطرف الدائن (البنك)
                entry.JournalEntryDetails.Add(new JournalEntryDetail { AccountId = creditAccountId, Debit = 0, Credit = loan.Amount, Description = entry.Description });

                entry.TotalDebit = loan.Amount;
                entry.TotalCredit = loan.Amount;

                db.JournalEntries.Add(entry);
                db.SaveChanges();
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"خطأ في قيد صرف القرض: {ex.Message}");
            }
        }

        // ====================================================================
        // 2. قيد سداد قسط القرض (Repayment)
        // من حـ/ البنك أو الصندوق (مدين) ---- إلى حـ/ ذمم قروض محامين (دائن)
        // ====================================================================
        public bool GenerateEntryForLoanRepayment(int receiptId, int loanTypeId, int userId)
        {
            try
            {
                var receipt = db.Receipts.Include(r => r.PaymentVoucher).FirstOrDefault(r => r.Id == receiptId);
                if (receipt == null) return false;

                if (db.JournalEntries.Any(j => j.SourceModule == "LoanRepayment" && j.SourceId == receiptId))
                    return true;

                var loanType = db.LoanTypes.Include(l => l.BankAccount).FirstOrDefault(l => l.Id == loanTypeId);

                // حساب البنك المحصل (مدين)
                int debitAccountId = loanType?.BankAccount?.RelatedAccountId ?? 0;
                if (debitAccountId == 0) throw new Exception("حساب البنك المحصل للقسط غير معرف.");

                // حساب سلف وقروض المحامين لتخفيضها (دائن)
                var receivablesAcc = db.Accounts.FirstOrDefault(a => a.Name.Contains("قروض") || a.Name.Contains("سلف"));
                if (receivablesAcc == null) throw new Exception("حساب ذمم القروض غير موجود في الدليل.");

                var entry = new JournalEntry
                {
                    EntryNumber = GetNextEntryNumber(),
                    EntryDate = receipt.BankPaymentDate,
                    ReferenceNumber = receipt.BankReceiptNumber ?? receipt.ReceiptNumber,

                    // استبدلنا receipt.Notes بـ receipt.BankReceiptNumber كمعلومة إضافية، أو يمكنك استخدام اسم المحامي
                    Description = $"سداد قسط ({loanType?.Name}) - {receipt.PaymentVoucher?.GraduateApplication?.ArabicName ?? "محامي"}",
                    SourceModule = "LoanRepayment",
                    SourceId = receiptId,
                    PostedDate = DateTime.Now,
                    JournalEntryDetails = new List<JournalEntryDetail>()
                };

                // الطرف المدين (البنك)
                entry.JournalEntryDetails.Add(new JournalEntryDetail { AccountId = debitAccountId, Debit = receipt.PaymentVoucher.TotalAmount, Credit = 0, Description = entry.Description });

                // الطرف الدائن (تخفيض ذمة القروض)
                entry.JournalEntryDetails.Add(new JournalEntryDetail { AccountId = receivablesAcc.Id, Debit = 0, Credit = receipt.PaymentVoucher.TotalAmount, Description = entry.Description });

                entry.TotalDebit = receipt.PaymentVoucher.TotalAmount;
                entry.TotalCredit = receipt.PaymentVoucher.TotalAmount;

                db.JournalEntries.Add(entry);
                db.SaveChanges();
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"خطأ في قيد سداد القسط: {ex.Message}");
            }
        }


        // ====================================================================
        // 3. قيد سند الصرف (Expense Voucher)
        // من حـ/ المصروفات (مدين) ---- إلى حـ/ البنك أو الصندوق (دائن)
        // ====================================================================
        public bool GenerateEntryForExpense(int expenseVoucherId, int userId)
        {
            try
            {
                var voucher = db.ExpenseVouchers.Include(e => e.Details).FirstOrDefault(e => e.Id == expenseVoucherId);
                if (voucher == null || voucher.IsPosted) return false;

                var entry = new JournalEntry
                {
                    EntryNumber = GetNextEntryNumber(),
                    EntryDate = voucher.VoucherDate,
                    ReferenceNumber = voucher.VoucherNumber,
                    Description = $"سند صرف للمستفيد: {voucher.BeneficiaryName} - {voucher.Notes}",
                    SourceModule = "ExpenseVoucher",
                    SourceId = voucher.Id,
                    PostedDate = DateTime.Now,
                    JournalEntryDetails = new List<JournalEntryDetail>()
                };

                // الطرف المدين (المصروفات المتعددة)
                foreach (var detail in voucher.Details)
                {
                    entry.JournalEntryDetails.Add(new JournalEntryDetail
                    {
                        AccountId = detail.AccountId,
                        Debit = detail.Amount,
                        Credit = 0,
                        Description = detail.Description ?? voucher.Notes
                    });
                }

                // الطرف الدائن (البنك أو الصندوق الذي دفعنا منه)
                entry.JournalEntryDetails.Add(new JournalEntryDetail
                {
                    AccountId = voucher.PaymentAccountId,
                    Debit = 0,
                    Credit = voucher.TotalAmount,
                    Description = $"صرف نقدي/شيك لصالح: {voucher.BeneficiaryName}"
                });

                entry.TotalDebit = voucher.TotalAmount;
                entry.TotalCredit = voucher.TotalAmount;

                db.JournalEntries.Add(entry);

                voucher.IsPosted = true;
                voucher.JournalEntryId = entry.Id;
                db.Entry(voucher).State = EntityState.Modified;

                db.SaveChanges();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ====================================================================
        // 4. قيد تحصيل شيك وارد (Cheque Clearance)
        // من حـ/ البنك (مدين) ---- إلى حـ/ شيكات برسم التحصيل (دائن)
        // ====================================================================
        public bool GenerateEntryForChequeClearance(int chequeId, int userId)
        {
            try
            {
                var cheque = db.Cheques.Include(c => c.BankAccount.RelatedAccount).FirstOrDefault(c => c.Id == chequeId);
                if (cheque == null || cheque.Status != "محصل" || cheque.Type != "وارد" || cheque.ClearanceJournalEntryId != null)
                    return false;

                // 1. حساب البنك الفعلي للنقابة (الطرف المدين - زادت أمواله)
                int bankGlAccountId = cheque.BankAccount?.RelatedAccountId ?? 0;
                if (bankGlAccountId == 0) throw new Exception("حساب البنك الفعلي غير مربوط بالدليل المحاسبي.");

                // 2. حساب الشيكات برسم التحصيل (الطرف الدائن - نقصت أوراقه)
                var underCollectionAccount = db.Accounts.FirstOrDefault(a => a.Name.Contains("برسم التحصيل") || a.Code == "1103");
                if (underCollectionAccount == null) throw new Exception("حساب 'شيكات برسم التحصيل' غير موجود في الدليل المحاسبي.");

                var entry = new JournalEntry
                {
                    EntryNumber = GetNextEntryNumber(),
                    EntryDate = cheque.StatusDate ?? DateTime.Now,
                    ReferenceNumber = cheque.ChequeNumber,
                    Description = $"تحصيل شيك وارد رقم {cheque.ChequeNumber} من: {cheque.PayeeName}",
                    SourceModule = "Cheques",
                    SourceId = cheque.Id,
                    PostedDate = DateTime.Now,
                    JournalEntryDetails = new List<JournalEntryDetail>()
                };

                // الطرف المدين (البنك)
                entry.JournalEntryDetails.Add(new JournalEntryDetail { AccountId = bankGlAccountId, Debit = cheque.Amount, Credit = 0, Description = entry.Description });

                // الطرف الدائن (شيكات برسم التحصيل)
                entry.JournalEntryDetails.Add(new JournalEntryDetail { AccountId = underCollectionAccount.Id, Debit = 0, Credit = cheque.Amount, Description = entry.Description });

                entry.TotalDebit = cheque.Amount;
                entry.TotalCredit = cheque.Amount;

                db.JournalEntries.Add(entry);
                db.SaveChanges(); // حفظ القيد للحصول على الـ Id

                // ربط القيد بالشيك
                cheque.ClearanceJournalEntryId = entry.Id;
                db.Entry(cheque).State = EntityState.Modified;
                db.SaveChanges();

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ====================================================================
        // 5. قيد مسيّر الرواتب (Payroll Compound Entry)
        // من حـ/ مصروف الرواتب (مدين بالكامل)
        //       إلى حـ/ البنك (دائن بالصافي)
        //       إلى حـ/ ذمم وتأمينات (دائن بالاستقطاعات)
        // ====================================================================
        public bool GenerateEntryForPayroll(int payrollId, int paymentBankAccountId, int userId)
        {
            try
            {
                var payroll = db.Payrolls.FirstOrDefault(p => p.Id == payrollId);
                if (payroll == null || payroll.IsApproved) return false;

                // 1. حساب مصروف الرواتب (5102)
                var expenseAccount = db.Accounts.FirstOrDefault(a => a.Code == "5102");
                // 2. حساب ذمم التأمينات والخصومات (2202)
                var payableAccount = db.Accounts.FirstOrDefault(a => a.Code == "2202");

                if (expenseAccount == null || payableAccount == null) throw new Exception("حسابات الرواتب غير مكتملة في الدليل المحاسبي.");

                var entry = new JournalEntry
                {
                    EntryNumber = GetNextEntryNumber(),
                    EntryDate = DateTime.Now,
                    ReferenceNumber = $"PR-{payroll.Year}-{payroll.Month:D2}",
                    Description = $"إثبات وصرف رواتب الموظفين لشهر {payroll.Month} / {payroll.Year}",
                    SourceModule = "Payroll",
                    SourceId = payroll.Id,
                    PostedDate = DateTime.Now,
                    JournalEntryDetails = new List<JournalEntryDetail>()
                };

                // الطرف المدين: مصروف الرواتب والأجور (إجمالي المستحقات Gross)
                entry.JournalEntryDetails.Add(new JournalEntryDetail { AccountId = expenseAccount.Id, Debit = payroll.TotalGrossPay, Credit = 0, Description = entry.Description });

                // الطرف الدائن الأول: البنك (صافي الرواتب المحولة Net)
                entry.JournalEntryDetails.Add(new JournalEntryDetail { AccountId = paymentBankAccountId, Debit = 0, Credit = payroll.TotalNetPay, Description = entry.Description });

                // الطرف الدائن الثاني: ذمم دائنة واستقطاعات (إجمالي الخصومات Deductions)
                if (payroll.TotalDeductions > 0)
                {
                    entry.JournalEntryDetails.Add(new JournalEntryDetail { AccountId = payableAccount.Id, Debit = 0, Credit = payroll.TotalDeductions, Description = $"استقطاعات رواتب شهر {payroll.Month}" });
                }

                entry.TotalDebit = payroll.TotalGrossPay;
                entry.TotalCredit = payroll.TotalGrossPay; // (Net + Deductions = Gross) متزن تماماً!

                db.JournalEntries.Add(entry);
                db.SaveChanges(); // حفظ للحصول على الـ ID

                // تحديث حالة مسير الرواتب
                payroll.IsApproved = true;
                payroll.JournalEntryId = entry.Id;
                db.Entry(payroll).State = EntityState.Modified;
                db.SaveChanges();

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ====================================================================
        // 6. قيد صرف سلفة لموظف (Employee Advance)
        // من حـ/ ذمم سلف الموظفين (مدين - زادت ذمة الموظف)
        //       إلى حـ/ البنك أو الصندوق (دائن - نقصت أموال النقابة)
        // ====================================================================
        public bool GenerateEntryForEmployeeAdvance(int advanceId, int bankAccountId, int userId)
        {
            try
            {
                var advance = db.EmployeeAdvances.Include(a => a.Employee).FirstOrDefault(a => a.Id == advanceId);
                if (advance == null) return false;

                // حساب سلف الموظفين (1202)
                var advanceAccount = db.Accounts.FirstOrDefault(a => a.Code == "1202");
                if (advanceAccount == null) throw new Exception("حساب سلف الموظفين غير موجود في الدليل المحاسبي.");

                var entry = new JournalEntry
                {
                    EntryNumber = GetNextEntryNumber(),
                    EntryDate = advance.RequestDate,
                    ReferenceNumber = $"ADV-{advance.Id}",
                    Description = $"صرف سلفة نقدية للموظف: {advance.Employee.FullName}",
                    SourceModule = "EmployeeAdvance",
                    SourceId = advance.Id,
                    PostedDate = DateTime.Now,
                    JournalEntryDetails = new List<JournalEntryDetail>()
                };

                // مدين: سلف الموظفين
                entry.JournalEntryDetails.Add(new JournalEntryDetail { AccountId = advanceAccount.Id, Debit = advance.TotalAmount, Credit = 0, Description = entry.Description });

                // دائن: البنك أو الصندوق المُحول منه
                entry.JournalEntryDetails.Add(new JournalEntryDetail { AccountId = bankAccountId, Debit = 0, Credit = advance.TotalAmount, Description = entry.Description });

                entry.TotalDebit = advance.TotalAmount;
                entry.TotalCredit = advance.TotalAmount;

                db.JournalEntries.Add(entry);
                db.SaveChanges();

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public void Dispose()
        {
            // 💡 نغلق الاتصال فقط وفقط إذا كانت الخدمة هي "المالك" الأصلي له
            if (_ownsDbContext && db != null)
            {
                db.Dispose();
            }
        }
    }
}