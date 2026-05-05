using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    public class Receipt
    {
        [Key, ForeignKey("PaymentVoucher")]
        public int Id { get; set; }

        [Required]
        public int Year { get; set; }

        [Required]
        public int SequenceNumber { get; set; }

        [NotMapped]
        public string ReceiptNumber => $"{SequenceNumber}/{Year}";

        [Required]
        [Display(Name = "تاريخ السداد")]
        public DateTime BankPaymentDate { get; set; }

        [Display(Name = "رقم وصل البنك")]
        [StringLength(100)]
        public string BankReceiptNumber { get; set; }

        public DateTime CreationDate { get; set; } = DateTime.Now;
        public int IssuedByUserId { get; set; }
        public string IssuedByUserName { get; set; }

        public virtual PaymentVoucher PaymentVoucher { get; set; }
    }
}