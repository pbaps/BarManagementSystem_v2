using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("PensionCases")]
    public class PensionCase
    {
        [Key]
        public int Id { get; set; }

        public int GraduateApplicationId { get; set; }
        [ForeignKey("GraduateApplicationId")]
        public virtual GraduateApplication Lawyer { get; set; }

        [Display(Name = "نوع التقاعد")]
        [StringLength(50)]
        public string PensionType { get; set; } // "طبيعي"، "طبي"، "وفاة"

        [Display(Name = "إجمالي سنوات المزاولة المحسوبة")]
        public int CalculatedPracticeYears { get; set; }

        // === الاعتمادات الطبية (لحالة التقاعد الطبي) ===
        [Display(Name = "يوجد تقرير كمسيون طبي معتمد؟")]
        public bool HasMedicalCommissionReport { get; set; } = false;

        [Display(Name = "رابط التقرير الطبي")]
        [StringLength(500)]
        public string MedicalReportUrl { get; set; }

        // === الحسابات المالية ===
        [Display(Name = "الراتب التقاعدي (قبل الخصومات)")]
        public decimal BaseCalculatedAmount { get; set; }

        [Display(Name = "الراتب النهائي المعتمد للصرف")]
        public decimal FinalApprovedAmount { get; set; } // الراتب بعد خصم الطوارئ أو تطبيق الاستثناء

        // === الاستثناءات (قرارات المجلس) ===
        [Display(Name = "هل يوجد استثناء بقرار مجلس؟")]
        public bool IsCouncilException { get; set; } = false; // إذا كان True، يتم تجاوز قوانين العمر والسنوات

        [Display(Name = "رقم وتفاصيل قرار المجلس (للاستثناءات والتخفيض)")]
        public string CouncilExceptionNotes { get; set; }

        [Display(Name = "تاريخ الاعتماد")]
        public DateTime? ApprovalDate { get; set; }
    }
}