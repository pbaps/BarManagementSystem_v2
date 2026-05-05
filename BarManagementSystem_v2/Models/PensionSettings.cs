using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("PensionSettings")]
    public class PensionSetting
    {
        [Key]
        public int Id { get; set; }

        // === 1. معايير التقاعد الطبيعي ===
        [Display(Name = "الحد الأدنى لعمر التقاعد الطبيعي")]
        public int NormalRetirementMinAge { get; set; } = 60;

        [Display(Name = "الحد الأدنى لسنوات المزاولة (طبيعي)")]
        public int NormalRetirementMinYears { get; set; } = 30;

        // === 2. معايير التقاعد الطبي (المرضي) ===
        [Display(Name = "الحد الأدنى لعمر التقاعد الطبي")]
        public int MedicalRetirementMinAge { get; set; } = 50;

        [Display(Name = "الحد الأدنى لسنوات المزاولة (طبي)")]
        public int MedicalRetirementMinYears { get; set; } = 15;

        // === 3. معايير تقاعد الوفاة ===
        [Display(Name = "الحد الأدنى لسنوات المزاولة (وفاة)")]
        public int DeceasedRetirementMinYears { get; set; } = 10;

        // === 4. المعادلات المالية ===
        [Display(Name = "مبلغ التقاعد الأساسي (عن كل سنة مزاولة)")]
        public decimal PensionAmountPerYear { get; set; } = 50.0m;

        [Display(Name = "مكافأة الزمالة (للمحامي المزاول عند الوفاة)")]
        public decimal ActiveZamalhAmount { get; set; } = 5000.0m;

        // === 5. الظروف الاستثنائية والطارئة ===
        [Display(Name = "نسبة الخصم العام (للظروف الطارئة) %")]
        public decimal GlobalEmergencyDiscountRate { get; set; } = 0.0m; // مثلا 20% خصم لجميع المتقاعدين في الأزمات

        [Display(Name = "ملاحظات وتبرير الخصم العام")]
        public string EmergencyNotes { get; set; }
    }
}