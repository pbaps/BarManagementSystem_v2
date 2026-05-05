using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "اسم المستخدم أو رقم الهوية مطلوب")]
        [Display(Name = "اسم المستخدم / رقم الهوية")]
        public string Username { get; set; }

        [Required(ErrorMessage = "كلمة المرور مطلوبة")]
        [DataType(DataType.Password)]
        [Display(Name = "كلمة المرور")]
        public string Password { get; set; }

        [Display(Name = "تذكرني؟")]
        public bool RememberMe { get; set; }
    }
}