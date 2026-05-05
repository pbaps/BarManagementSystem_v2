using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Models
{
    public class BoardMember
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم العضو مطلوب")]
        [Display(Name = "اسم العضو (مثال: الأستاذ / فلان الفلاني)")]
        [StringLength(150)]
        public string Name { get; set; }

        [Required(ErrorMessage = "الصفة أو المنصب مطلوب")]
        [Display(Name = "الصفة (مثال: نقيب المحامين، أمين السر...)")]
        [StringLength(100)]
        public string Title { get; set; }

        [Display(Name = "الترتيب (لأولوية الظهور في الطباعة)")]
        public int DisplayOrder { get; set; }

        [Display(Name = "حالة العضو (فعال/غير فعال)")]
        public bool IsActive { get; set; } = true;
    }
}