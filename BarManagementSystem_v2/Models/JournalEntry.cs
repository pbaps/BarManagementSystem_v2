using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    public class JournalEntry
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string EntryNumber { get; set; }

        [Required]
        public DateTime EntryDate { get; set; }

        [Required]
        public string Description { get; set; }

        // 👇 أضف هذا الحقل هنا 👇
        [StringLength(100)]
        [Display(Name = "الرقم المرجعي")]
        public string ReferenceNumber { get; set; }
        // 👆 ---------------- 👆

        public decimal TotalDebit { get; set; }
        public decimal TotalCredit { get; set; }

        [StringLength(50)]
        public string SourceModule { get; set; }
        public int? SourceId { get; set; }

        public DateTime PostedDate { get; set; } = DateTime.Now;

        public virtual ICollection<JournalEntryDetail> JournalEntryDetails { get; set; } = new List<JournalEntryDetail>();
    }

    public class JournalEntryDetail
    {
        [Key]
        public int Id { get; set; }

        public int JournalEntryId { get; set; }
        [ForeignKey("JournalEntryId")]
        public virtual JournalEntry JournalEntry { get; set; }

        public int AccountId { get; set; }
        [ForeignKey("AccountId")]
        public virtual Account Account { get; set; }

        public decimal Debit { get; set; }
        public decimal Credit { get; set; }

        public string Description { get; set; }
    }
}