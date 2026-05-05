using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.ViewModels
{
    public class ApplicantLoginViewModel
    {
        [Required(ErrorMessage = "رقم الهوية أو البريد الإلكتروني مطلوب")]
        [Display(Name = "رقم الهوية / البريد الإلكتروني")]
        public string Username { get; set; }

        [Required(ErrorMessage = "كلمة المرور مطلوبة")]
        [DataType(DataType.Password)]
        [Display(Name = "كلمة المرور المؤقتة")]
        public string Password { get; set; }
    }
}