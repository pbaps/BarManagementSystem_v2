using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class UserTypeViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم الصلاحية بالعربية مطلوب")]
        [Display(Name = "اسم الصلاحية (عربي)")]
        public string NameArabic { get; set; }

        [Required(ErrorMessage = "اسم الصلاحية بالإنجليزية مطلوب")]
        [Display(Name = "اسم الصلاحية (English)")]
        public string NameEnglish { get; set; }
    }
}