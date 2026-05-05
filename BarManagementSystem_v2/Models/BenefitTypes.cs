using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("BenefitTypes")]
    public class BenefitType
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "طبيعة الاستفادة")]
        [StringLength(100)]
        public string Name { get; set; } // مثال: مصاريف جنازة، راتب تقاعدي، زمالة

        [Display(Name = "وصف الاستفادة والشروط")]
        public string Description { get; set; }

        [Display(Name = "هل تصرف دورياً (راتب)؟")]
        public bool IsRecurring { get; set; } = false; // true = راتب شهري، false = دفعة مقطوعة
    }
}