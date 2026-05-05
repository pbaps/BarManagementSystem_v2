using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("Cheques")]
    public class Cheque
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "رقم الشيك مطلوب")]
        [Display(Name = "رقم الشيك")]
        [StringLength(50)]
        public string ChequeNumber { get; set; }

        [Required(ErrorMessage = "تاريخ الاستحقاق مطلوب")]
        [Display(Name = "تاريخ الاستحقاق")]
        public DateTime DueDate { get; set; }

        [Required]
        [Display(Name = "قيمة الشيك")]
        public decimal Amount { get; set; }

        [Required]
        [Display(Name = "البنك المسحوب عليه (مصدر الشيك)")]
        [StringLength(100)]
        public string SourceBankName { get; set; }

        [Required]
        [Display(Name = "الاسم / المستفيد")]
        [StringLength(150)]
        public string PayeeName { get; set; }

        [Required]
        [Display(Name = "نوع الشيك")]
        public string Type { get; set; } // "وارد" (مقبوضات) أو "صادر" (مدفوعات)

        [Required]
        [Display(Name = "حالة الشيك")]
        public string Status { get; set; } = "برسم التحصيل"; // الحالات: برسم التحصيل، محصل، مرتجع

        [Display(Name = "تاريخ تغيير الحالة")]
        public DateTime? StatusDate { get; set; }

        // حساب البنك الخاص بالنقابة الذي سيتم إيداع/صرف الشيك منه
        [Required(ErrorMessage = "يجب تحديد بنك النقابة")]
        [Display(Name = "حساب النقابة البنكي")]
        public int BankAccountId { get; set; }
        [ForeignKey("BankAccountId")]
        public virtual BankAccount BankAccount { get; set; }

        [Display(Name = "البيان / ملاحظات")]
        public string Notes { get; set; }

        // ربط الشيك بالقيد المحاسبي الذي نشأ عند تحصيله أو إرجاعه
        public int? ClearanceJournalEntryId { get; set; }
        [ForeignKey("ClearanceJournalEntryId")]
        public virtual JournalEntry ClearanceJournalEntry { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}