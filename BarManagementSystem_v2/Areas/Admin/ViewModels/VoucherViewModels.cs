using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class VoucherIndexViewModel
    {
        public List<PaymentVoucher> UnpaidTraineeVouchers { get; set; } = new List<PaymentVoucher>();
        public List<PaymentVoucher> UnpaidGeneralVouchers { get; set; } = new List<PaymentVoucher>();
        public List<PaymentVoucher> PaidVouchers { get; set; } = new List<PaymentVoucher>();
    }

    public class CreateVoucherViewModel
    {
        public int? GraduateApplicationId { get; set; }
        public string TraineeName { get; set; }
        public string CurrentTraineeStatus { get; set; }
        public DateTime ExpiryDate { get; set; } = DateTime.Now.AddDays(7);
        public string PaymentMethod { get; set; } = "نقدي";
        public List<FeeSelection> Fees { get; set; } = new List<FeeSelection>();
    }



    // الكلاس الفرعي الذي يمثل كل سطر (رسم) داخل الجدول
    public class VoucherFeeItemViewModel
    {
        public int FeeTypeId { get; set; }
        public string FeeTypeName { get; set; }

        public int BankAccountId { get; set; }
        public string BankName { get; set; }

        public decimal Amount { get; set; }
        public string CurrencySymbol { get; set; }

        public bool IsSelected { get; set; }
    }

    public class FeeSelection
    {
        public int FeeTypeId { get; set; }
        public string FeeTypeName { get; set; }
        public decimal Amount { get; set; }
        public string CurrencySymbol { get; set; } = "₪";
        public int BankAccountId { get; set; }
        public string BankName { get; set; }
        public bool IsSelected { get; set; }
    }
}