using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    public class CouncilRequest
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ApplicantId { get; set; }
        [ForeignKey("ApplicantId")]
        public virtual GraduateApplication Applicant { get; set; }

        [Required(ErrorMessage = "نوع الطلب مطلوب")]
        [StringLength(100)]
        [Display(Name = "نوع الطلب")]
        public string RequestType { get; set; }

        [Required(ErrorMessage = "موضوع الطلب مطلوب")]
        [StringLength(255)]
        [Display(Name = "الموضوع")]
        public string Subject { get; set; }

        [Required(ErrorMessage = "تفاصيل الطلب مطلوبة")]
        [Display(Name = "التفاصيل")]
        public string Content { get; set; }

        [Display(Name = "تاريخ التقديم")]
        public DateTime RequestDate { get; set; }

        [StringLength(500)]
        [Display(Name = "مسار المرفقات")]
        public string AttachmentPath { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "حالة الطلب")]
        public string Status { get; set; } // جديد، قيد المراجعة، مدرج بالجلسة، مكتمل، مرفوض

        [Display(Name = "ملاحظات أمانة السر")]
        public string SecretaryNotes { get; set; }

        [Display(Name = "قرار المجلس")]
        public string CouncilDecision { get; set; }

        [Display(Name = "تاريخ القرار")]
        public DateTime? DecisionDate { get; set; }
    }
}