using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System.Linq;
using System.Data.Entity;
using System.Web.Mvc;
using System.Net;
using System;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    public class JournalEntriesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==========================================
        // 1. عرض سجل القيود اليومية (دفتر اليومية)
        // ==========================================
        public ActionResult Index(string searchTerm)
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_View"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            // استخدام الاسم الصحيح JournalEntryDetails
            IQueryable<JournalEntry> query = db.JournalEntries
                                               .Include(j => j.JournalEntryDetails)
                                               .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(j => j.Description.Contains(searchTerm) || j.Id.ToString() == searchTerm);
                ViewBag.SearchTerm = searchTerm;
            }

            var entries = query.OrderByDescending(j => j.EntryDate)
                               .ThenByDescending(j => j.Id)
                               .Take(200)
                               .ToList();

            return View(entries);
        }

        // ==========================================
        // 2. عرض تفاصيل القيد وطباعته (سند القيد)
        // ==========================================
        public ActionResult Details(int? id)
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_View"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            // استخدام الاسم الصحيح JournalEntryDetails
            var entry = db.JournalEntries
                          .Include(j => j.JournalEntryDetails.Select(l => l.Account))
                          .FirstOrDefault(j => j.Id == id);

            if (entry == null) return HttpNotFound();

            return View(entry);
        }

        // ==========================================
        // 3. تقرير دفتر الأستاذ العام / كشف حساب (General Ledger)
        // ==========================================
        [HttpGet]
        public ActionResult GeneralLedger(int? accountId, DateTime? fromDate, DateTime? toDate)
        {
            if (!PermissionHelper.HasPermission("Financials_View"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            // جلب قائمة الحسابات للقائمة المنسدلة
            ViewBag.AccountsList = new SelectList(db.Accounts.OrderBy(a => a.Code), "Id", "Name");

            var model = new BarManagementSystem_v2.Areas.Admin.ViewModels.LedgerReportViewModel();

            // تعيين تواريخ افتراضية (بداية الشهر الحالي حتى اليوم)
            model.FromDate = fromDate ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            model.ToDate = toDate ?? DateTime.Now.Date.AddDays(1).AddTicks(-1);

            if (accountId.HasValue)
            {
                var account = db.Accounts.Find(accountId);
                if (account == null) return HttpNotFound();

                model.AccountId = account.Id;
                model.AccountName = account.Name;
                model.AccountCode = account.Code;
                ViewBag.AccountsList = new SelectList(db.Accounts.OrderBy(a => a.Code), "Id", "Name", account.Id);

                // 1. حساب الرصيد الافتتاحي (مجموع الحركات قبل تاريخ البداية)
                var openingTransactions = db.JournalEntryDetails
                    .Include(d => d.JournalEntry)
                    .Where(d => d.AccountId == accountId && d.JournalEntry.EntryDate < model.FromDate)
                    .ToList();

                // المعادلة: الرصيد = إجمالي المدين - إجمالي الدائن
                model.OpeningBalance = openingTransactions.Sum(d => d.Debit) - openingTransactions.Sum(d => d.Credit);

                // 2. جلب الحركات خلال الفترة المحددة
                var periodTransactions = db.JournalEntryDetails
                    .Include(d => d.JournalEntry)
                    .Where(d => d.AccountId == accountId && d.JournalEntry.EntryDate >= model.FromDate && d.JournalEntry.EntryDate <= model.ToDate)
                    .OrderBy(d => d.JournalEntry.EntryDate)
                    .ThenBy(d => d.JournalEntry.Id)
                    .ToList();

                decimal runningBalance = model.OpeningBalance;

                // 3. تجهيز بيانات العرض مع حساب الرصيد التراكمي
                foreach (var t in periodTransactions)
                {
                    runningBalance += (t.Debit - t.Credit);

                    model.Transactions.Add(new BarManagementSystem_v2.Areas.Admin.ViewModels.LedgerTransaction
                    {
                        Date = t.JournalEntry.EntryDate,
                        EntryNumber = t.JournalEntry.EntryNumber,
                        JournalEntryId = t.JournalEntry.Id,
                        Description = string.IsNullOrEmpty(t.Description) ? t.JournalEntry.Description : t.Description,
                        Debit = t.Debit,
                        Credit = t.Credit,
                        Balance = runningBalance
                    });
                }

                model.TotalDebit = periodTransactions.Sum(d => d.Debit);
                model.TotalCredit = periodTransactions.Sum(d => d.Credit);
                model.ClosingBalance = runningBalance;
            }

            return View(model);
        }

        // ==========================================
        // 4. تقرير حركة الصندوق النقدي (Daily Cash Report)
        // ==========================================
        [HttpGet]
        public ActionResult CashBoxReport(DateTime? targetDate)
        {
            if (!PermissionHelper.HasPermission("Financials_View"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            DateTime date = targetDate ?? DateTime.Today;

            // 💡 ابحث عن حساب الصندوق النقدي (يُفضل استخدام الكود إذا كان ثابتاً مثل 1101، أو البحث بالاسم)
            var cashAccount = db.Accounts.FirstOrDefault(a => a.Name.Contains("صندوق") || a.Code == "1101");
            if (cashAccount == null)
            {
                TempData["SweetError"] = "حساب الصندوق غير معرف في الدليل المحاسبي.";
                return RedirectToAction("Index");
            }

            var model = new BarManagementSystem_v2.Areas.Admin.ViewModels.CashBoxReportViewModel
            {
                ReportDate = date,
                AccountName = cashAccount.Name
            };

            // 1. حساب الرصيد الافتتاحي (كل الحركات قبل بداية هذا اليوم)
            var priorTransactions = db.JournalEntryDetails
                .Include(d => d.JournalEntry)
                .Where(d => d.AccountId == cashAccount.Id && d.JournalEntry.EntryDate < date)
                .ToList();

            model.OpeningBalance = priorTransactions.Sum(d => d.Debit) - priorTransactions.Sum(d => d.Credit);

            // 2. جلب حركات اليوم المحدد فقط
            var nextDay = date.AddDays(1);
            var todayTransactions = db.JournalEntryDetails
                .Include(d => d.JournalEntry)
                .Where(d => d.AccountId == cashAccount.Id && d.JournalEntry.EntryDate >= date && d.JournalEntry.EntryDate < nextDay)
                .OrderBy(d => d.JournalEntry.Id)
                .ToList();

            // 3. تصنيف الحركات (مقبوضات / مدفوعات)
            foreach (var t in todayTransactions)
            {
                var trans = new BarManagementSystem_v2.Areas.Admin.ViewModels.CashTransaction
                {
                    EntryNumber = t.JournalEntry.EntryNumber,
                    Description = string.IsNullOrEmpty(t.Description) ? t.JournalEntry.Description : t.Description,
                    Amount = t.Debit > 0 ? t.Debit : t.Credit,
                    ReferenceNumber = t.JournalEntry.ReferenceNumber
                };

                if (t.Debit > 0) // الصندوق مدين = دخلت أموال للصندوق (مقبوضات)
                {
                    model.Incomes.Add(trans);
                    model.TotalIncomes += t.Debit;
                }
                else if (t.Credit > 0) // الصندوق دائن = خرجت أموال من الصندوق (مدفوعات)
                {
                    model.Expenses.Add(trans);
                    model.TotalExpenses += t.Credit;
                }
            }

            model.ClosingBalance = model.OpeningBalance + model.TotalIncomes - model.TotalExpenses;

            return View(model);
        }

        // ==========================================
        // 3.1 طباعة دفتر الأستاذ العام / كشف حساب
        // ==========================================
        [HttpGet]
        public ActionResult PrintLedger(int? accountId, DateTime? fromDate, DateTime? toDate)
        {
            if (!PermissionHelper.HasPermission("Financials_View"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            if (accountId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var model = new BarManagementSystem_v2.Areas.Admin.ViewModels.LedgerReportViewModel();

            model.FromDate = fromDate ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            model.ToDate = toDate ?? DateTime.Now.Date.AddDays(1).AddTicks(-1);

            var account = db.Accounts.Find(accountId);
            if (account == null) return HttpNotFound();

            model.AccountId = account.Id;
            model.AccountName = account.Name;
            model.AccountCode = account.Code;

            // 1. حساب الرصيد الافتتاحي
            var openingTransactions = db.JournalEntryDetails
                .Include(d => d.JournalEntry)
                .Where(d => d.AccountId == accountId && d.JournalEntry.EntryDate < model.FromDate)
                .ToList();

            model.OpeningBalance = openingTransactions.Sum(d => d.Debit) - openingTransactions.Sum(d => d.Credit);

            // 2. جلب الحركات خلال الفترة
            var periodTransactions = db.JournalEntryDetails
                .Include(d => d.JournalEntry)
                .Where(d => d.AccountId == accountId && d.JournalEntry.EntryDate >= model.FromDate && d.JournalEntry.EntryDate <= model.ToDate)
                .OrderBy(d => d.JournalEntry.EntryDate)
                .ThenBy(d => d.JournalEntry.Id)
                .ToList();

            decimal runningBalance = model.OpeningBalance;

            // 3. تجهيز بيانات العرض
            foreach (var t in periodTransactions)
            {
                runningBalance += (t.Debit - t.Credit);

                model.Transactions.Add(new BarManagementSystem_v2.Areas.Admin.ViewModels.LedgerTransaction
                {
                    Date = t.JournalEntry.EntryDate,
                    EntryNumber = t.JournalEntry.EntryNumber,
                    JournalEntryId = t.JournalEntry.Id,
                    Description = string.IsNullOrEmpty(t.Description) ? t.JournalEntry.Description : t.Description,
                    Debit = t.Debit,
                    Credit = t.Credit,
                    Balance = runningBalance
                });
            }

            model.TotalDebit = periodTransactions.Sum(d => d.Debit);
            model.TotalCredit = periodTransactions.Sum(d => d.Credit);
            model.ClosingBalance = runningBalance;

            return View(model);
        }




        // ==========================================
        // 5. ميزان المراجعة (Trial Balance) بالمجاميع والأرصدة
        // ==========================================
        [HttpGet]
        public ActionResult TrialBalance(DateTime? fromDate, DateTime? toDate)
        {
            if (!PermissionHelper.HasPermission("Financials_View")) return RedirectToAction("AccessDenied", "AdminLogin");

            var model = new BarManagementSystem_v2.Areas.Admin.ViewModels.TrialBalanceReportViewModel
            {
                FromDate = fromDate,
                ToDate = toDate
            };

            var query = db.JournalEntryDetails.Include(d => d.JournalEntry).Include(d => d.Account).AsQueryable();

            if (fromDate.HasValue) query = query.Where(d => d.JournalEntry.EntryDate >= fromDate.Value);
            if (toDate.HasValue)
            {
                var endOfDay = toDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(d => d.JournalEntry.EntryDate <= endOfDay);
            }

            // تجميع الحركات لكل حساب
            var groupedData = query.GroupBy(d => new { d.Account.Id, d.Account.Code, d.Account.Name })
                                   .Select(g => new
                                   {
                                       AccountCode = g.Key.Code,
                                       AccountName = g.Key.Name,
                                       TotalDebit = g.Sum(x => x.Debit),
                                       TotalCredit = g.Sum(x => x.Credit)
                                   }).OrderBy(x => x.AccountCode).ToList();

            foreach (var item in groupedData)
            {
                decimal balance = item.TotalDebit - item.TotalCredit;

                // تخطي الحسابات الصفرية تماماً (التي لم يحدث عليها حركة)
                if (item.TotalDebit == 0 && item.TotalCredit == 0) continue;

                model.Items.Add(new BarManagementSystem_v2.Areas.Admin.ViewModels.TrialBalanceItem
                {
                    AccountCode = item.AccountCode,
                    AccountName = item.AccountName,
                    TotalDebit = item.TotalDebit,
                    TotalCredit = item.TotalCredit,
                    BalanceDebit = balance > 0 ? balance : 0,
                    BalanceCredit = balance < 0 ? Math.Abs(balance) : 0
                });
            }

            model.GrandTotalDebit = model.Items.Sum(i => i.TotalDebit);
            model.GrandTotalCredit = model.Items.Sum(i => i.TotalCredit);
            model.GrandBalanceDebit = model.Items.Sum(i => i.BalanceDebit);
            model.GrandBalanceCredit = model.Items.Sum(i => i.BalanceCredit);

            return View(model);
        }

        // ==========================================
        // 6. إنشاء سند قيد يومية يدوي (Manual Journal Entry)
        // ==========================================
        [HttpGet]
        public ActionResult CreateManual()
        {
            if (!PermissionHelper.HasPermission("Financials_Add")) return RedirectToAction("AccessDenied", "AdminLogin");

            ViewBag.AccountsList = new SelectList(db.Accounts.Where(a => a.IsTransactional).OrderBy(a => a.Code).Select(a => new { a.Id, Name = a.Code + " - " + a.Name }), "Id", "Name");
            return View(new BarManagementSystem_v2.Areas.Admin.ViewModels.CreateManualEntryViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateManual(BarManagementSystem_v2.Areas.Admin.ViewModels.CreateManualEntryViewModel model)
        {
            if (!PermissionHelper.HasPermission("Financials_Add")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                // تنظيف الصفوف الفارغة التي أرسلتها الواجهة
                var validDetails = model.Details.Where(d => d.AccountId > 0 && (d.Debit > 0 || d.Credit > 0)).ToList();

                if (validDetails.Count < 2)
                {
                    TempData["SweetError"] = "يجب إدخال طرفين على الأقل للقيد المحاسبي.";
                }
                else if (validDetails.Sum(d => d.Debit) != validDetails.Sum(d => d.Credit))
                {
                    TempData["SweetError"] = "القيد غير متزن! إجمالي المدين يجب أن يساوي إجمالي الدائن.";
                }
                else
                {
                    using (var transaction = db.Database.BeginTransaction())
                    {
                        try
                        {
                            // توليد رقم قيد جديد
                            var lastEntry = db.JournalEntries.OrderByDescending(j => j.Id).FirstOrDefault();
                            long nextNo = 1000;
                            if (lastEntry != null && long.TryParse(lastEntry.EntryNumber, out long lastSeq)) nextNo = lastSeq + 1;

                            var entry = new JournalEntry
                            {
                                EntryNumber = nextNo.ToString(),
                                EntryDate = model.EntryDate,
                                ReferenceNumber = model.ReferenceNumber,
                                Description = model.Description,
                                SourceModule = "Manual",
                                SourceId = 0,
                                PostedDate = DateTime.Now,
                                TotalDebit = validDetails.Sum(d => d.Debit),
                                TotalCredit = validDetails.Sum(d => d.Credit),
                                JournalEntryDetails = validDetails.Select(d => new JournalEntryDetail
                                {
                                    AccountId = d.AccountId,
                                    Debit = d.Debit,
                                    Credit = d.Credit,
                                    Description = string.IsNullOrEmpty(d.Description) ? model.Description : d.Description
                                }).ToList()
                            };

                            db.JournalEntries.Add(entry);
                            db.SaveChanges();
                            transaction.Commit();

                            Services.AuditService.LogAction("قيد يدوي", "JournalEntries", $"تم إنشاء قيد يدوي رقم {entry.EntryNumber} بقيمة {entry.TotalDebit}");
                            TempData["SweetSuccess"] = "تم حفظ وترحيل القيد اليدوي بنجاح.";
                            return RedirectToAction("Details", new { id = entry.Id });
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            TempData["SweetError"] = "حدث خطأ أثناء الحفظ: " + ex.Message;
                        }
                    }
                }
            }

            ViewBag.AccountsList = new SelectList(db.Accounts.Where(a => a.IsTransactional).OrderBy(a => a.Code).Select(a => new { a.Id, Name = a.Code + " - " + a.Name }), "Id", "Name");
            return View(model);
        }

        // ==========================================
        // 7. قائمة الدخل (Income Statement)
        // ==========================================
        [HttpGet]
        public ActionResult IncomeStatement(DateTime? fromDate, DateTime? toDate)
        {
            if (!PermissionHelper.HasPermission("Financials_View")) return RedirectToAction("AccessDenied", "AdminLogin");

            var model = new BarManagementSystem_v2.Areas.Admin.ViewModels.IncomeStatementViewModel
            {
                FromDate = fromDate ?? new DateTime(DateTime.Now.Year, 1, 1),
                ToDate = toDate ?? DateTime.Now.Date
            };

            var endOfDay = model.ToDate.Value.Date.AddDays(1).AddTicks(-1);

            // جلب الحركات الخاصة بالإيرادات والمصروفات خلال الفترة
            var transactions = db.JournalEntryDetails.Include(d => d.JournalEntry).Include(d => d.Account)
                .Where(d => d.JournalEntry.EntryDate >= model.FromDate && d.JournalEntry.EntryDate <= endOfDay)
                .ToList();

            // 1. الإيرادات (تبدأ بـ 4) -> الرصيد الطبيعي = دائن - مدين
            var revenues = transactions.Where(t => t.Account.Code.StartsWith("4"))
                .GroupBy(t => new { t.Account.Code, t.Account.Name })
                .Select(g => new BarManagementSystem_v2.Areas.Admin.ViewModels.ReportAccountItem
                {
                    AccountCode = g.Key.Code,
                    AccountName = g.Key.Name,
                    Balance = g.Sum(x => x.Credit) - g.Sum(x => x.Debit)
                }).Where(a => a.Balance != 0).OrderBy(a => a.AccountCode).ToList();

            // 2. المصروفات (تبدأ بـ 5) -> الرصيد الطبيعي = مدين - دائن
            var expenses = transactions.Where(t => t.Account.Code.StartsWith("5"))
                .GroupBy(t => new { t.Account.Code, t.Account.Name })
                .Select(g => new BarManagementSystem_v2.Areas.Admin.ViewModels.ReportAccountItem
                {
                    AccountCode = g.Key.Code,
                    AccountName = g.Key.Name,
                    Balance = g.Sum(x => x.Debit) - g.Sum(x => x.Credit)
                }).Where(a => a.Balance != 0).OrderBy(a => a.AccountCode).ToList();

            model.Revenues = revenues;
            model.Expenses = expenses;
            model.TotalRevenues = revenues.Sum(r => r.Balance);
            model.TotalExpenses = expenses.Sum(e => e.Balance);

            return View(model);
        }

        // ==========================================
        // 8. الميزانية العمومية المركز المالي (Balance Sheet)
        // ==========================================
        [HttpGet]
        public ActionResult BalanceSheet(DateTime? asOfDate)
        {
            if (!PermissionHelper.HasPermission("Financials_View")) return RedirectToAction("AccessDenied", "AdminLogin");

            var model = new BarManagementSystem_v2.Areas.Admin.ViewModels.BalanceSheetViewModel
            {
                AsOfDate = asOfDate ?? DateTime.Now.Date
            };

            var endOfDay = model.AsOfDate.Date.AddDays(1).AddTicks(-1);

            // جلب جميع الحركات حتى تاريخ الميزانية لتحديد الأرصدة المتراكمة
            var allTransactions = db.JournalEntryDetails.Include(d => d.JournalEntry).Include(d => d.Account)
                .Where(d => d.JournalEntry.EntryDate <= endOfDay)
                .ToList();

            // 1. الأصول (تبدأ بـ 1) -> الرصيد = مدين - دائن
            model.Assets = allTransactions.Where(t => t.Account.Code.StartsWith("1"))
                .GroupBy(t => new { t.Account.Code, t.Account.Name })
                .Select(g => new BarManagementSystem_v2.Areas.Admin.ViewModels.ReportAccountItem
                {
                    AccountCode = g.Key.Code,
                    AccountName = g.Key.Name,
                    Balance = g.Sum(x => x.Debit) - g.Sum(x => x.Credit)
                }).Where(a => a.Balance != 0).OrderBy(a => a.AccountCode).ToList();

            // 2. الخصوم/الالتزامات (تبدأ بـ 2) -> الرصيد = دائن - مدين
            model.Liabilities = allTransactions.Where(t => t.Account.Code.StartsWith("2"))
                .GroupBy(t => new { t.Account.Code, t.Account.Name })
                .Select(g => new BarManagementSystem_v2.Areas.Admin.ViewModels.ReportAccountItem
                {
                    AccountCode = g.Key.Code,
                    AccountName = g.Key.Name,
                    Balance = g.Sum(x => x.Credit) - g.Sum(x => x.Debit)
                }).Where(a => a.Balance != 0).OrderBy(a => a.AccountCode).ToList();

            // 3. حقوق الملكية (تبدأ بـ 3) -> الرصيد = دائن - مدين
            model.Equities = allTransactions.Where(t => t.Account.Code.StartsWith("3"))
                .GroupBy(t => new { t.Account.Code, t.Account.Name })
                .Select(g => new BarManagementSystem_v2.Areas.Admin.ViewModels.ReportAccountItem
                {
                    AccountCode = g.Key.Code,
                    AccountName = g.Key.Name,
                    Balance = g.Sum(x => x.Credit) - g.Sum(x => x.Debit)
                }).Where(a => a.Balance != 0).OrderBy(a => a.AccountCode).ToList();

            // 4. حساب الفائض/العجز (Net Income) لترحيله للميزانية (تبدأ بـ 4 أو 5)
            var totalRevenues = allTransactions.Where(t => t.Account.Code.StartsWith("4")).Sum(t => t.Credit - t.Debit);
            var totalExpenses = allTransactions.Where(t => t.Account.Code.StartsWith("5")).Sum(t => t.Debit - t.Credit);

            model.TotalAssets = model.Assets.Sum(a => a.Balance);
            model.TotalLiabilities = model.Liabilities.Sum(l => l.Balance);
            model.TotalEquities = model.Equities.Sum(e => e.Balance);
            model.NetIncome = totalRevenues - totalExpenses;

            return View(model);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}