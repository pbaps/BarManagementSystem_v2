using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    // ==========================================
    // موديلات ميزان المراجعة
    // ==========================================
    public class TrialBalanceReportViewModel
    {
        [Display(Name = "من تاريخ")]
        public DateTime? FromDate { get; set; }

        [Display(Name = "إلى تاريخ")]
        public DateTime? ToDate { get; set; }

        public List<TrialBalanceItem> Items { get; set; } = new List<TrialBalanceItem>();

        public decimal GrandTotalDebit { get; set; }
        public decimal GrandTotalCredit { get; set; }
        public decimal GrandBalanceDebit { get; set; }
        public decimal GrandBalanceCredit { get; set; }
    }

    public class TrialBalanceItem
    {
        public string AccountCode { get; set; }
        public string AccountName { get; set; }
        public decimal TotalDebit { get; set; }
        public decimal TotalCredit { get; set; }
        public decimal BalanceDebit { get; set; }
        public decimal BalanceCredit { get; set; }
    }

    // ==========================================
    // موديلات القيد اليدوي
    // ==========================================
    public class CreateManualEntryViewModel
    {
        [Required(ErrorMessage = "تاريخ القيد مطلوب")]
        [Display(Name = "تاريخ القيد")]
        public DateTime EntryDate { get; set; } = DateTime.Now;

        [Display(Name = "رقم المرجع (رقم فاتورة أو مستند)")]
        public string ReferenceNumber { get; set; }

        [Required(ErrorMessage = "البيان الرئيسي مطلوب")]
        [Display(Name = "البيان الرئيسي للقيد")]
        public string Description { get; set; }

        public List<ManualEntryDetailViewModel> Details { get; set; } = new List<ManualEntryDetailViewModel>();
    }

    public class ManualEntryDetailViewModel
    {
        public int AccountId { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public string Description { get; set; }
    }

    // ==========================================
    // موديلات القوائم الختامية (الدخل والميزانية)
    // ==========================================
    public class ReportAccountItem
    {
        public string AccountCode { get; set; }
        public string AccountName { get; set; }
        public decimal Balance { get; set; }
    }

    public class IncomeStatementViewModel
    {
        [Display(Name = "من تاريخ")]
        public DateTime? FromDate { get; set; }
        [Display(Name = "إلى تاريخ")]
        public DateTime? ToDate { get; set; }

        public List<ReportAccountItem> Revenues { get; set; } = new List<ReportAccountItem>();
        public List<ReportAccountItem> Expenses { get; set; } = new List<ReportAccountItem>();

        public decimal TotalRevenues { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal NetIncome => TotalRevenues - TotalExpenses; // الفائض أو العجز
    }

    public class BalanceSheetViewModel
    {
        [Display(Name = "كما في تاريخ")]
        public DateTime AsOfDate { get; set; }

        public List<ReportAccountItem> Assets { get; set; } = new List<ReportAccountItem>();
        public List<ReportAccountItem> Liabilities { get; set; } = new List<ReportAccountItem>();
        public List<ReportAccountItem> Equities { get; set; } = new List<ReportAccountItem>();

        public decimal TotalAssets { get; set; }
        public decimal TotalLiabilities { get; set; }
        public decimal TotalEquities { get; set; }
        public decimal NetIncome { get; set; } // الفائض المرحل من قائمة الدخل

        // يجب أن يتساوى هذا الرقم مع TotalAssets
        public decimal TotalLiabilitiesAndEquity => TotalLiabilities + TotalEquities + NetIncome;
    }
}