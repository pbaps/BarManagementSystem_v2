using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("LawyerHeirs")]
    public class LawyerHeir
    {
        [Key]
        public int Id { get; set; }

        // ربط مع المحامي المتوفي
        public int GraduateApplicationId { get; set; }
        [ForeignKey("GraduateApplicationId")]
        public virtual GraduateApplication Lawyer { get; set; }

        [Required]
        [Display(Name = "اسم الوريث / المستفيد")]
        [StringLength(200)]
        public string HeirName { get; set; }

        [Display(Name = "رقم الهوية")]
        [StringLength(50)]
        public string NationalId { get; set; }

        [Required]
        [Display(Name = "صلة القرابة")]
        [StringLength(50)]
        public string KinshipRelation { get; set; } // مثال: زوجة، ابن، ابنة، أب

        [Display(Name = "نسبة الاستفادة (%)")]
        public double? BenefitPercentage { get; set; } // حصة الوريث الشرعية من الراتب

        [Display(Name = "هل الحساب فعال؟")]
        public bool IsActive { get; set; } = true; // لإيقاف حصة الابن إذا بلغ السن القانوني مثلاً

        // 💡 إضافة الحالة المالية وإيقاف الصرف
        [Display(Name = "حالة الصرف")]
        [StringLength(50)]
        public string PaymentStatus { get; set; } = "فعال"; // "فعال"، "موقوف لعدم تحديث البيانات"، "موقوف نهائياً (زواج/عمل)"

        // 💡 ربط الوريث بوثائقه (العلاقة)
        public virtual System.Collections.Generic.ICollection<HeirDocument> Documents { get; set; }

    }
}