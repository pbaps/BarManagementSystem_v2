using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class CreateExpenseVoucherViewModel
    {
        [Required(ErrorMessage = "تاريخ السند مطلوب")]
        [Display(Name = "تاريخ السند")]
        public DateTime VoucherDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "اسم المستفيد مطلوب")]
        [Display(Name = "اسم المستفيد (الجهة المقبوضة)")]
        public string BeneficiaryName { get; set; }

        [Required]
        [Display(Name = "طريقة الدفع")]
        public string PaymentMethod { get; set; } = "نقدي";

        [Display(Name = "رقم الشيك / المرجع")]
        public string ReferenceNumber { get; set; }

        [Required(ErrorMessage = "البيان مطلوب")]
        [Display(Name = "البيان / الملاحظات")]
        public string Notes { get; set; }

        [Required(ErrorMessage = "يجب تحديد حساب الدفع")]
        [Display(Name = "حساب الدفع (الصندوق/البنك)")]
        public int PaymentAccountId { get; set; }

        public List<ExpenseDetailViewModel> Details { get; set; } = new List<ExpenseDetailViewModel>();
    }

    public class ExpenseDetailViewModel
    {
        public int AccountId { get; set; }
        public decimal Amount { get; set; }
        public string Description { get; set; }
    }
}