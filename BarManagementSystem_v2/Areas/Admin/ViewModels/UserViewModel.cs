using System.ComponentModel.DataAnnotations;
using System.Web;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class UserViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "الاسم الكامل مطلوب")]
        [Display(Name = "الاسم الكامل")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "اسم المستخدم مطلوب")]
        [Display(Name = "اسم المستخدم (للإدارة) / رقم الهوية")]
        public string Username { get; set; }

        [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
        [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة")]
        [Display(Name = "البريد الإلكتروني")]
        public string Email { get; set; }

        [Display(Name = "كلمة المرور")]
        // كلمة المرور مطلوبة فقط عند الإنشاء (Id == 0)
        public string Password { get; set; }

        [Display(Name = "نوع الصلاحية")]
        [Required(ErrorMessage = "يجب اختيار نوع الصلاحية")]
        public int UserTypeId { get; set; }

        [Display(Name = "حالة الحساب")]
        public bool IsActive { get; set; }

        [Display(Name = "الصورة الشخصية")]
        public HttpPostedFileBase ProfileImageFile { get; set; } // لاستقبال الملف المرفوع
        public string CurrentProfileImagePath { get; set; } // لعرض الصورة الحالية

        // لعرض اسم الصلاحية في الجدول
        public string UserTypeName { get; set; }


        [Display(Name = "ربط بحساب عضو مجلس")]
        public int? BoardMemberId { get; set; }
    }
}