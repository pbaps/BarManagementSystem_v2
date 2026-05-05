using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class CashBoxReportViewModel
    {
        [Display(Name = "تاريخ الحركة")]
        public DateTime ReportDate { get; set; }

        public string AccountName { get; set; }

        public decimal OpeningBalance { get; set; }

        // المقبوضات (الطرف المدين للصندوق)
        public List<CashTransaction> Incomes { get; set; } = new List<CashTransaction>();

        // المدفوعات (الطرف الدائن للصندوق)
        public List<CashTransaction> Expenses { get; set; } = new List<CashTransaction>();

        public decimal TotalIncomes { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal ClosingBalance { get; set; }
    }

    public class CashTransaction
    {
        public string EntryNumber { get; set; }
        public string Description { get; set; }
        public decimal Amount { get; set; }
        public string ReferenceNumber { get; set; }
    }
}