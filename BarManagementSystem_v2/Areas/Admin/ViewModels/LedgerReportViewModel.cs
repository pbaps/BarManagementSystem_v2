using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class LedgerReportViewModel
    {
        [Display(Name = "اسم الحساب")]
        public string AccountName { get; set; }

        [Display(Name = "رقم الدليل")]
        public string AccountCode { get; set; }

        public int AccountId { get; set; }

        [Display(Name = "من تاريخ")]
        public DateTime? FromDate { get; set; }

        [Display(Name = "إلى تاريخ")]
        public DateTime? ToDate { get; set; }

        // الرصيد الافتتاحي (الرصيد المتراكم قبل فترة التقرير المختارة)
        [Display(Name = "الرصيد الافتتاحي")]
        public decimal OpeningBalance { get; set; }

        // رصيد نهاية الفترة
        [Display(Name = "الرصيد الختامي")]
        public decimal ClosingBalance { get; set; }

        public decimal TotalDebit { get; set; }
        public decimal TotalCredit { get; set; }

        // تفاصيل الحركات
        public List<LedgerTransaction> Transactions { get; set; } = new List<LedgerTransaction>();
    }

    public class LedgerTransaction
    {
        public DateTime Date { get; set; }
        public string EntryNumber { get; set; }
        public int JournalEntryId { get; set; }
        public string Description { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }

        // الرصيد المتحرك (Running Balance) بعد هذه الحركة
        public decimal Balance { get; set; }
    }
}