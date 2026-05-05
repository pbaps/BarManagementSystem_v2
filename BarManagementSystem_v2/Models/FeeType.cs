using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    public class FeeType
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(150)]
        [Display(Name = "اسم الرسم")]
        public string Name { get; set; } // مثال: رسوم أداء اليمين، رسوم امتحان القبول

        [Required]
        [Display(Name = "القيمة الافتراضية")]
        public decimal DefaultAmount { get; set; }

        [Required]
        [Display(Name = "البنك الافتراضي للتحصيل")]
        public int BankAccountId { get; set; }
        [ForeignKey("BankAccountId")]
        public virtual BankAccount BankAccount { get; set; }

        [Display(Name = "حساب الإيراد المرتبط")]
        public int? RevenueAccountId { get; set; }
        [ForeignKey("RevenueAccountId")]
        public virtual Account RevenueAccount { get; set; }

        public bool IsActive { get; set; } = true;

        // --- ⬇️ ⬇️ الإضافات الجديدة الخاصة بالطوابع ⬇️ ⬇️ ---

        [Display(Name = "نسبة المحامي (عشري)")]
        [DefaultValue(0)]
        public decimal LawyerPercentage { get; set; } = 0; // مثال: 0.40 تعني 40%

        [Display(Name = "نسبة النقابة (عشري)")]
        [DefaultValue(1)]
        public decimal BarSharePercentage { get; set; } = 1; // الافتراضي 1 (أي 100%)
    }
}