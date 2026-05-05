using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("ExpenseVouchers")]
    public class ExpenseVoucher
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "رقم السند")]
        public string VoucherNumber { get; set; }

        [Required]
        [Display(Name = "تاريخ الصرف")]
        public DateTime VoucherDate { get; set; }

        [Required]
        [Display(Name = "اسم المستفيد")]
        public string BeneficiaryName { get; set; }

        [Required]
        [Display(Name = "طريقة الدفع")]
        public string PaymentMethod { get; set; }

        [Display(Name = "المرجع (شيك/حوالة)")]
        public string ReferenceNumber { get; set; }

        [Required]
        [Display(Name = "حساب الدفع (الصندوق/البنك)")]
        public int PaymentAccountId { get; set; }

        [ForeignKey("PaymentAccountId")]
        public virtual Account PaymentAccount { get; set; }

        [Display(Name = "إجمالي المبلغ")]
        public decimal TotalAmount { get; set; }

        [Display(Name = "البيان العام")]
        public string Notes { get; set; }

        public bool IsPosted { get; set; } = false;

        public int? JournalEntryId { get; set; }
        [ForeignKey("JournalEntryId")]
        public virtual JournalEntry JournalEntry { get; set; }

        public virtual ICollection<ExpenseVoucherDetail> Details { get; set; } = new List<ExpenseVoucherDetail>();
    }

    [Table("ExpenseVoucherDetails")]
    public class ExpenseVoucherDetail
    {
        [Key]
        public int Id { get; set; }

        public int ExpenseVoucherId { get; set; }
        [ForeignKey("ExpenseVoucherId")]
        public virtual ExpenseVoucher ExpenseVoucher { get; set; }

        [Required]
        public int AccountId { get; set; } // حساب المصروف
        [ForeignKey("AccountId")]
        public virtual Account Account { get; set; }

        public decimal Amount { get; set; }
        public string Description { get; set; }
    }
}