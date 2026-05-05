using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    public class PaymentVoucher
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "المستفيد (الخريج/المحامي)")]
        public int? GraduateApplicationId { get; set; }
        [ForeignKey("GraduateApplicationId")]
        public virtual GraduateApplication GraduateApplication { get; set; }

        [Display(Name = "رقم مرجعي / بيان")]
        [StringLength(100)]
        public string CheckNumber { get; set; }

        [Required]
        [Display(Name = "الإجمالي")]
        public decimal TotalAmount { get; set; }

        [Required]
        [Display(Name = "تاريخ الانتهاء")]
        public DateTime ExpiryDate { get; set; } = DateTime.Now.AddDays(7);

        [Required]
        [Display(Name = "تاريخ الإصدار")]
        public DateTime IssueDate { get; set; } = DateTime.Now;

        [Required]
        [Display(Name = "طريقة الدفع")]
        [StringLength(50)]
        public string PaymentMethod { get; set; } // نقدي / بنكي

        [Required]
        [Display(Name = "الحالة")]
        [StringLength(50)]
        public string Status { get; set; } = "صادر"; // صادر، مسدد، ملغى

        public int IssuedByUserId { get; set; }
        public string IssuedByUserName { get; set; }

        public virtual ICollection<VoucherDetail> VoucherDetails { get; set; } = new List<VoucherDetail>();
        public virtual Receipt Receipt { get; set; }


        [Display(Name = "مسار صورة الإيصال المرفوع")]
        public string UploadedReceiptPath { get; set; }

        [Display(Name = "هل تم رفع الإيصال؟")]
        public bool IsReceiptUploaded { get; set; }

        [Display(Name = "ملاحظات / سبب التعديل أو الإلغاء")]
        public string Notes { get; set; }
    }

    public class VoucherDetail
    {
        [Key]
        public int Id { get; set; }

        public int PaymentVoucherId { get; set; }
        [ForeignKey("PaymentVoucherId")]
        public virtual PaymentVoucher PaymentVoucher { get; set; }

        public int FeeTypeId { get; set; }
        [ForeignKey("FeeTypeId")]
        public virtual FeeType FeeType { get; set; }

        public int BankAccountId { get; set; }
        [ForeignKey("BankAccountId")]
        public virtual BankAccount BankAccount { get; set; }

        [Required]
        public decimal Amount { get; set; }

        [Display(Name = "البيان")]
        public string Description { get; set; }
    }
}