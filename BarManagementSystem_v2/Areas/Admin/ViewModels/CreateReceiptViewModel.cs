using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class CreateReceiptViewModel
    {
        public int PaymentVoucherId { get; set; }

        [Display(Name = "اسم المستفيد")]
        public string TraineeName { get; set; }

        public string CurrentTraineeStatus { get; set; }

        [Display(Name = "المبلغ الإجمالي")]
        public decimal TotalAmount { get; set; }

        public string CurrencySymbol { get; set; }

        [Required(ErrorMessage = "تاريخ السداد مطلوب")]
        [Display(Name = "تاريخ السداد الفعلي")]
        [DataType(DataType.Date)]
        public DateTime BankPaymentDate { get; set; } = DateTime.Now;

        [Display(Name = "رقم الوصل البنكي (إن وجد)")]
        public string BankReceiptNumber { get; set; }

        [Display(Name = "ملاحظات")]
        public string Notes { get; set; }

        [Display(Name = "تفعيل المتدرب/المحامي فوراً؟")]
        public bool ActivateTrainee { get; set; } = true;

        [Display(Name = "صورة الفيشة البنكية (اختياري)")]
        public HttpPostedFileBase ReceiptImage { get; set; }

        public List<ReceiptVoucherDetail> Details { get; set; } = new List<ReceiptVoucherDetail>();
    }

    public class ReceiptVoucherDetail
    {
        public int FeeTypeId { get; set; }
        public string FeeTypeName { get; set; }
        public decimal Amount { get; set; }
        public string CurrencySymbol { get; set; }
        public int BankAccountId { get; set; }
        public string BankName { get; set; }

        [Required(ErrorMessage = "مطلوب")]
        public string BankReceiptNumber { get; set; }
    }
}