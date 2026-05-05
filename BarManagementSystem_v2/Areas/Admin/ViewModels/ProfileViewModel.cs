using System.ComponentModel.DataAnnotations;
using System.Web;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class ProfileViewModel
    {
        public int Id { get; set; }

        [Display(Name = "الاسم الكامل")]
        [Required(ErrorMessage = "الاسم مطلوب")]
        public string FullName { get; set; }

        [Display(Name = "اسم المستخدم")]
        public string Username { get; set; }

        [Display(Name = "البريد الإلكتروني")]
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        public string CurrentProfileImagePath { get; set; }
        public HttpPostedFileBase ProfileImageFile { get; set; }

        [Display(Name = "كلمة المرور الحالية")]
        public string CurrentPassword { get; set; }

        [Display(Name = "كلمة المرور الجديدة")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "كلمة المرور قصيرة جداً")]
        public string NewPassword { get; set; }

        [Display(Name = "تأكيد كلمة المرور")]
        [Compare("NewPassword", ErrorMessage = "كلمة المرور غير متطابقة")]
        public string ConfirmPassword { get; set; }
    }
}