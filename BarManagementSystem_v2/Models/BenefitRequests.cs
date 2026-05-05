using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("BenefitRequests")]
    public class BenefitRequest
    {
        [Key]
        public int Id { get; set; }

        // ربط مع المحامي (متوفي أو متقاعد)
        public int GraduateApplicationId { get; set; }
        [ForeignKey("GraduateApplicationId")]
        public virtual GraduateApplication Lawyer { get; set; }

        // ربط مع طبيعة الاستفادة
        public int BenefitTypeId { get; set; }
        [ForeignKey("BenefitTypeId")]
        public virtual BenefitType BenefitType { get; set; }

        [Display(Name = "تاريخ فتح الطلب")]
        public DateTime RequestDate { get; set; } = DateTime.Now;

        [Display(Name = "قيمة الاستفادة المعتمدة")]
        public decimal? ApprovedAmount { get; set; }

        [Display(Name = "حالة الطلب")]
        [StringLength(50)]
        public string Status { get; set; } = "قيد الدراسة"; // قيد الدراسة، معتمد من المجلس، مرفوض، موقوف

        [Display(Name = "قرار المجلس وملاحظاته")]
        public string CouncilDecisionNotes { get; set; }

        [Display(Name = "تاريخ قرار المجلس")]
        public DateTime? DecisionDate { get; set; }

        [Display(Name = "رابط مسح الأوراق الثبوتية (حصر إرث، شهادة وفاة)")]
        [StringLength(500)]
        public string AttachedDocumentsUrl { get; set; }
    }
}