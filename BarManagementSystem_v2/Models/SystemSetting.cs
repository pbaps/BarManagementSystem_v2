using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("SystemSettings")]
    public class SystemSetting
    {
        [Key]
        [StringLength(100)]
        public string SettingKey { get; set; } // المفتاح (مثلاً: ExamFeeEnabled)

        [Required]
        public string SettingValue { get; set; } // القيمة (مثلاً: true, 2025-01-01, 50)

        public int? ValueInt { get; set; }

        [StringLength(200)]
        public string Description { get; set; } // وصف للإعداد (اختياري)

        public bool IsStampEnabled { get; set; } = true;
    }
}