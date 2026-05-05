using System;
using System.ComponentModel.DataAnnotations;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2.ViewModels
{
    public class ExamApplicationViewModel
    {
        [Required(ErrorMessage = "الاسم الكامل مطلوب")]
        [Display(Name = "الاسم الكامل")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "رقم الهوية مطلوب")]
        [Display(Name = "رقم الهوية")]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "الرجاء إدخال رقم هوية صحيح مكون من 9 أرقام")]
        public string NationalIdNumber { get; set; }

        [Required(ErrorMessage = "تاريخ الميلاد مطلوب")]
        [Display(Name = "تاريخ الميلاد")]
        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; }

        [Required(ErrorMessage = "الجنس مطلوب")]
        [Display(Name = "الجنس")]
        public int GenderId { get; set; }
        public SelectList Genders { get; set; } // للقائمة المنسدلة

        [Required(ErrorMessage = "رقم الجوال مطلوب")]
        [Display(Name = "رقم الجوال")]
        public string MobileNumber { get; set; }

        [Display(Name = "رقم الواتساب (اختياري)")]
        public string WhatsAppNumber { get; set; }

        [Display(Name = "معرف تليجرام (Chat ID)")]
        public long? TelegramChatId { get; set; }

        [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
        [Display(Name = "البريد الإلكتروني")]
        [EmailAddress(ErrorMessage = "الرجاء إدخال بريد إلكتروني صحيح")]
        public string Email { get; set; }

        // --- المؤهلات ---
        [Required(ErrorMessage = "سنة التخرج (ثانوية) مطلوبة")]
        [Display(Name = "سنة التخرج")]
        public int? HighSchoolYear { get; set; }  

        [Required(ErrorMessage = "معدل الثانوية مطلوب")]
        [Display(Name = "المعدل (%)")]
        [Range(50, 100, ErrorMessage = "المعدل يجب أن يكون بين 50 و 100")]
        public double? HighSchoolPercentage { get; set; }  

        [Required(ErrorMessage = "اسم الجامعة مطلوب")]
        [Display(Name = "اسم الجامعة")]
        public string UniversityName { get; set; }

        [Required(ErrorMessage = "سنة التخرج (جامعة) مطلوبة")]
        [Display(Name = "سنة التخرج")]
        public int? BachelorYear { get; set; } 

        [Required(ErrorMessage = "معدل الجامعة مطلوب")]
        [Display(Name = "المعدل (%)")]
        [Range(60, 100, ErrorMessage = "المعدل يجب أن يكون بين 60 و 100")]
        public double? BachelorPercentage { get; set; }  

        // --- المرفقات (HttpPostedFileBase) ---
        [Required(ErrorMessage = "الرجاء إرفاق شهادة الثانوية العامة")]
        [Display(Name = "شهادة الثانوية العامة (PDF/Image)")]
        public HttpPostedFileBase HighSchoolCertificateFile { get; set; }

        [Required(ErrorMessage = "الرجاء إرفاق الشهادة الجامعية")]
        [Display(Name = "الشهادة الجامعية (PDF/Image)")]
        public HttpPostedFileBase BachelorCertificateFile { get; set; }

        [Required(ErrorMessage = "الرجاء إرفاق صورة الهوية")]
        [Display(Name = "صورة الهوية الشخصية")]
        public HttpPostedFileBase PersonalIdFile { get; set; }
    }
}