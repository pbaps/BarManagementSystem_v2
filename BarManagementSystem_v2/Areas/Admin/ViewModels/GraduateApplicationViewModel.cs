using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2.ViewModels
{
    public class GraduateApplicationViewModel
    {
        public int Id { get; set; }

        // ==========================================
        // 1. البيانات الشخصية الأساسية
        // ==========================================
        [Required(ErrorMessage = "الاسم الرباعي بالعربية مطلوب")]
        [Display(Name = "الاسم الرباعي (عربي)")]
        public string ArabicName { get; set; }

        [Display(Name = "الاسم (إنجليزي)")]
        public string EnglishName { get; set; }
        public string MembershipId { get; set; }

        [Required(ErrorMessage = "رقم الهوية مطلوب")]
        [Display(Name = "رقم الهوية")]
        public string NationalIdNumber { get; set; }

        [Required(ErrorMessage = "نوع الهوية مطلوب")]
        [Display(Name = "نوع الهوية")]
        public int NationalIdTypeId { get; set; }

        [Required(ErrorMessage = "تاريخ الميلاد مطلوب")]
        [Display(Name = "تاريخ الميلاد")]
        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; }

        [Display(Name = "مكان الميلاد")]
        public string BirthPlace { get; set; }

        [Required(ErrorMessage = "الجنسية مطلوبة")]
        [Display(Name = "الجنسية")]
        public string Nationality { get; set; }

        [Required(ErrorMessage = "الجنس مطلوب")]
        [Display(Name = "الجنس")]
        public int GenderId { get; set; }

        // ==========================================
        // 2. البيانات الإدارية (الحالة والمشرف)
        // ==========================================
        [Display(Name = "حالة الطلب")]
        public int ApplicationStatusId { get; set; }

        [Display(Name = "المشرف")]
        public int? SupervisorId { get; set; }

        // ==========================================
        // 3. البيانات المرتبطة (Contact & Bank)
        // ==========================================
        public ContactInfo ContactInfo { get; set; } = new ContactInfo();

        [Display(Name = "اسم البنك")]
        public string BankName { get; set; }

        [Display(Name = "فرع البنك")]
        public string BankBranch { get; set; }

        [Display(Name = "رقم الحساب")]
        public string AccountNumber { get; set; }

        [Display(Name = "الآيبان (IBAN)")]
        public string Iban { get; set; }

        // ==========================================
        // 4. رفع الملفات (الصورة الشخصية والمرفقات)
        // ==========================================
        [Display(Name = "الصورة الشخصية")]
        public HttpPostedFileBase PersonalPhotoFile { get; set; }
        public string PersonalPhotoPath { get; set; }

        // متغيرات للتعامل مع نوافذ (Modals) المؤهلات والمرفقات
        public Qualification NewQualification { get; set; } = new Qualification();

        public int? NewAttachmentTypeId { get; set; }
        public HttpPostedFileBase NewAttachmentFile { get; set; }

        // ==========================================
        // 5. القوائم المنسدلة (Dropdowns)
        // ==========================================
        public IEnumerable<SelectListItem> Genders { get; set; }
        public IEnumerable<SelectListItem> NationalIdTypes { get; set; }
        public IEnumerable<SelectListItem> ApplicationStatuses { get; set; }
        public IEnumerable<SelectListItem> Countries { get; set; }
        public IEnumerable<SelectListItem> Governorates { get; set; }
        public IEnumerable<SelectListItem> QualificationTypes { get; set; }
        public IEnumerable<SelectListItem> AttachmentTypes { get; set; }


        [Display(Name = "تاريخ بدء التدريب")]
        [DataType(DataType.Date)]
        public DateTime? TrainingStartDate { get; set; }

        [Display(Name = "تاريخ نهاية التدريب")]
        [DataType(DataType.Date)]
        public DateTime? TrainingEndDate { get; set; }

        [Display(Name = "تاريخ المزاولة")]
        [DataType(DataType.Date)]
        public DateTime? PracticeStartDate { get; set; }

        [Display(Name = "رقم القيد / العضوية")]
        public string TraineeSerialNo { get; set; }

        // === بيانات المكتب ===
        [Display(Name = "اسم المكتب")]
        public string OfficeName { get; set; }
        [Display(Name = "مدينة المكتب")]
        public string OfficeCity { get; set; }
        [Display(Name = "شارع المكتب")]
        public string OfficeStreet { get; set; }
        [Display(Name = "هاتف المكتب")]
        public string OfficePhone { get; set; }
        [Display(Name = "جوال المكتب")]
        public string OfficeMobile { get; set; }

        // ==========================================
        // === حقول حالة الوفاة للواجهة ===
        // ==========================================
        [Display(Name = "تاريخ الوفاة")]
        [DataType(DataType.Date)]
        public DateTime? DeathDate { get; set; }

        [Display(Name = "ملاحظات الوفاة")]
        public string DeathNotes { get; set; }
    }
}