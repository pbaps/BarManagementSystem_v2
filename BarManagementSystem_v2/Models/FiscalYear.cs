using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("FiscalYears")]
    public class FiscalYear
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم السنة المالية مطلوب")]
        [StringLength(50)]
        [Display(Name = "السنة المالية")]
        public string Name { get; set; } // مثال: "2026" أو "2026-2027"

        [Required]
        [Display(Name = "تاريخ البداية")]
        public DateTime StartDate { get; set; }

        [Required]
        [Display(Name = "تاريخ النهاية")]
        public DateTime EndDate { get; set; }

        [Display(Name = "سنة مفعلة/حالية")]
        public bool IsCurrent { get; set; }

        [Display(Name = "مغلقة؟")]
        public bool IsClosed { get; set; }

        public string CreatedByUserId { get; set; }
        public DateTime CreationDate { get; set; } = DateTime.Now;
    }
}