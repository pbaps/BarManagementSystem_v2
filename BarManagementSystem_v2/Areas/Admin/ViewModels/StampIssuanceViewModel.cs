using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class StampIssuanceViewModel
    {
        [Required(ErrorMessage = "يرجى اختيار المتعهد")]
        [Display(Name = "المتعهد")]
        public int SelectedContractorId { get; set; }

        [Required(ErrorMessage = "يرجى اختيار دفتر واحد على الأقل")]
        [Display(Name = "الدفاتر")]
        public List<int> SelectedBookIds { get; set; }

        public List<StampBook> AvailableBooksList { get; set; }
        public SelectList ContractorsList { get; set; }
    }

    public class StampIssuanceReceiptViewModel
    {
        public int ReceiptId { get; set; }
        public string ReceiptFullNumber { get; set; }
        public DateTime PaymentDate { get; set; }
        public string ContractorName { get; set; }
        public string IssuedByUserName { get; set; }
        public decimal TotalAmount { get; set; }
        public string CurrencySymbol { get; set; }
        public string TotalAmountInWords { get; set; }
        public List<StampIssuanceReceiptDetail> Details { get; set; }
    }

    public class StampIssuanceReceiptDetail
    {
        public string Description { get; set; }
        public decimal Amount { get; set; }
    }
}