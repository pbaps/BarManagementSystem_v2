using System;
using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class CertificateGeneratorViewModel
    {
        public int AdvocateId { get; set; }

        [Display(Name = "اسم المحامي/ة")]
        public string AdvocateName { get; set; }

        [Display(Name = "رقم العضوية/القيد")]
        public string MembershipNumber { get; set; }

        [Display(Name = "تاريخ الإجازة (المزاولة)")]
        public string PracticeDate { get; set; }

        [Display(Name = "سجل المحامين (الصفة)")]
        public string RegistryType { get; set; } // مزاول، متدرب، إلخ

        public string RegistryYear { get; set; } // لعام 2026 مثلاً

        [Required(ErrorMessage = "يرجى تحديد نوع الإفادة")]
        [Display(Name = "نوع الإفادة المُراد إصدارها")]
        public string CertificateType { get; set; }

        [Display(Name = "اسم البنك المُوجه له الكتاب (في حال كتب البنوك)")]
        public string BankName { get; set; } = "فلسطين";

        [Required(ErrorMessage = "يرجى تحديد المُوقّع")]
        [Display(Name = "عضو المجلس المُوقّع")]
        public string SignatoryName { get; set; }

        public string SignatoryTitle { get; set; } // سيتم تعبئته آلياً بناءً على الاسم
    }
}