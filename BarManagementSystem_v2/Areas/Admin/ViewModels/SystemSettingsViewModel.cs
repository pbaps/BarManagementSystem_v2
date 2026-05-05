using System;
using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class SystemSettingsViewModel
    {
        // =========================================================
        // 1. إعدادات القبول والامتحانات
        // =========================================================
        [Required(ErrorMessage = "تاريخ البدء مطلوب")]
        [Display(Name = "تاريخ بدء التسجيل للامتحان")]
        [DataType(DataType.Date)]
        public DateTime ExamRegistrationStartDate { get; set; }

        [Required(ErrorMessage = "تاريخ الانتهاء مطلوب")]
        [Display(Name = "تاريخ انتهاء التسجيل للامتحان")]
        [DataType(DataType.Date)]
        public DateTime ExamRegistrationEndDate { get; set; }

        [Required(ErrorMessage = "معدل الثانوية مطلوب")]
        [Display(Name = "الحد الأدنى لمعدل الثانوية العامة (%)")]
        [Range(75, 100, ErrorMessage = "المعدل يجب أن يكون بين 75 و 100")]
        public double MinHighSchoolScore { get; set; }

        [Required(ErrorMessage = "معدل البكالوريوس مطلوب")]
        [Display(Name = "الحد الأدنى لمعدل البكالوريوس (%)")]
        [Range(65, 100, ErrorMessage = "المعدل يجب أن يكون بين 65 و 100")]
        public double MinBachelorScore { get; set; }

        [Display(Name = "تفعيل رسوم تسجيل الامتحان")]
        public bool IsExamFeeEnabled { get; set; }

        // =========================================================
        // 2. إعدادات التدريب والمزاولة
        // =========================================================
        [Required(ErrorMessage = "عدد ساعات التدريب مطلوب")]
        [Display(Name = "عدد ساعات التدريب والدورات المطلوبة")]
        [Range(0, 1000, ErrorMessage = "يرجى إدخال قيمة منطقية")]
        public int RequiredTrainingHours { get; set; }

        [Required(ErrorMessage = "تاريخ انتهاء فترة السماح مطلوب")]
        [Display(Name = "تاريخ انتهاء فترة السماح لتجديد المزاولة")]
        [DataType(DataType.Date)]
        public DateTime RenewalGracePeriodEndDate { get; set; }

        // =========================================================
        // 3. إعدادات الحضور الذكي
        // =========================================================
        [Display(Name = "خط العرض (Latitude)")]
        [Required(ErrorMessage = "مطلوب لتحديد الموقع")]
        public string OfficeLatitude { get; set; }

        [Display(Name = "خط الطول (Longitude)")]
        [Required(ErrorMessage = "مطلوب لتحديد الموقع")]
        public string OfficeLongitude { get; set; }

        [Display(Name = "نطاق السماح (متر)")]
        [Range(10, 5000, ErrorMessage = "النطاق يجب أن يكون بين 10 و 5000 متر")]
        public int AllowedRadiusMeters { get; set; } = 100;

        [Display(Name = "تفعيل نظام امتحان القبول بالكامل")]
        public bool IsExamSystemEnabled { get; set; }

        // =========================================================
        // 4. إعدادات المالية والختم الإلكتروني
        // =========================================================
        [Display(Name = "تفعيل الختم الإلكتروني")]
        public bool IsStampEnabled { get; set; } // 💡 تم إضافة الحقل هنا ليقرأه الـ View بدون أخطاء
    }
}