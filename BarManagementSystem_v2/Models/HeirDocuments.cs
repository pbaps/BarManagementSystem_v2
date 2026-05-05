using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("HeirDocuments")]
    public class HeirDocument
    {
        [Key]
        public int Id { get; set; }

        // ربط مع الوريث
        public int LawyerHeirId { get; set; }
        [ForeignKey("LawyerHeirId")]
        public virtual LawyerHeir Heir { get; set; }

        [Required]
        [Display(Name = "نوع الوثيقة المطلوبة")]
        [StringLength(100)]
        public string DocumentType { get; set; } // أمثلة: حجة عزوبية، حجة ترمل، إفادة جامعية، شهادة قيد مدرسي

        [Display(Name = "تاريخ الإصدار/الإحضار")]
        [DataType(DataType.Date)]
        public DateTime? IssueDate { get; set; }

        [Display(Name = "تاريخ انتهاء الصلاحية")]
        [DataType(DataType.Date)]
        public DateTime? ExpiryDate { get; set; } // 💡 هنا مربط الفرس: الإفادة الجامعية تنتهي كل فصل، وحجة العزوبية كل 6 أشهر

        [Display(Name = "حالة الوثيقة")]
        [StringLength(50)]
        public string Status { get; set; } = "مطلوبة"; // "مطلوبة"، "تم التسليم"، "منتهية الصلاحية"

        [Display(Name = "صورة الوثيقة (مسار الملف)")]
        [StringLength(500)]
        public string DocumentUrl { get; set; }

        [Display(Name = "ملاحظات الموظف")]
        public string Notes { get; set; }
    }
}