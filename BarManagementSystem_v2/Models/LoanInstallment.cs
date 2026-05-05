using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("LoanInstallments")]
    public class LoanInstallment
    {
        [Key]
        public int Id { get; set; }

        public int LoanApplicationId { get; set; }

        [ForeignKey("LoanApplicationId")]
        public virtual LoanApplication LoanApplication { get; set; }

        [Display(Name = "رقم القسط")]
        public int InstallmentNumber { get; set; }

        [Display(Name = "تاريخ الاستحقاق")]
        public DateTime DueDate { get; set; }

        [Display(Name = "مبلغ القسط")]
        public decimal Amount { get; set; }

        public bool IsPaid { get; set; } = false;

        [StringLength(50)]
        public string Status { get; set; } = "غير مدفوع";

        // === الربط مع النظام المالي ===

        [Display(Name = "رقم قسيمة السداد")]
        public int? PaymentVoucherId { get; set; }

        [ForeignKey("PaymentVoucherId")]
        public virtual PaymentVoucher PaymentVoucher { get; set; }

        [Display(Name = "رقم الإيصال المالي")]
        public int? ReceiptId { get; set; }

        [ForeignKey("ReceiptId")]
        public virtual Receipt Receipt { get; set; }
    }
}