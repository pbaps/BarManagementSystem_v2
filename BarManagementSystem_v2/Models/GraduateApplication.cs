using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    public class GraduateApplication
    {
        [Key]
        [Display(Name = "رقم الطلب")]
        public int Id { get; set; }

        [Required(ErrorMessage = "الاسم باللغة العربية مطلوب")]
        [Display(Name = "الاسم باللغة العربية")]
        [StringLength(200)]
        public string ArabicName { get; set; }

        [Display(Name = "الاسم باللغة الإنجليزية")]
        [StringLength(200)]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "رقم الهوية مطلوب")]
        [Display(Name = "رقم الهوية")]
        [StringLength(50)]
        public string NationalIdNumber { get; set; }

        [Required(ErrorMessage = "نوع الهوية مطلوب")]
        [Display(Name = "نوع الهوية")]
        public int NationalIdTypeId { get; set; }
        [ForeignKey("NationalIdTypeId")]
        public virtual NationalIdType NationalIdType { get; set; }

        [Required(ErrorMessage = "تاريخ الميلاد مطلوب")]
        [Display(Name = "تاريخ الميلاد")]
        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; }

        [Display(Name = "مكان الميلاد")]
        [StringLength(100)]
        public string BirthPlace { get; set; }

        [Display(Name = "الجنسية")]
        [StringLength(100)]
        public string Nationality { get; set; }

        [Required(ErrorMessage = "الجنس مطلوب")]
        [Display(Name = "الجنس")]
        public int GenderId { get; set; }
        [ForeignKey("GenderId")]
        public virtual Gender Gender { get; set; }

        [Required(ErrorMessage = "حالة الطلب مطلوبة")]
        [Display(Name = "حالة الطلب")]
        public int ApplicationStatusId { get; set; }
        [ForeignKey("ApplicationStatusId")]
        public virtual ApplicationStatus ApplicationStatus { get; set; }

        [Display(Name = "الصورة الشخصية")]
        [StringLength(500)]
        public string PersonalPhotoPath { get; set; }

        [Display(Name = "تاريخ تقديم الطلب")]
        public DateTime SubmissionDate { get; set; }

        // العلاقة مع جدول المستخدمين
        public int? UserId { get; set; }
        [ForeignKey("UserId")]
        public virtual User User { get; set; }

        // العلاقة مع امتحان القبول
        public int? ExamApplicationId { get; set; }
        [ForeignKey("ExamApplicationId")]
        public virtual ExamApplication ExamApplication { get; set; }

        // العلاقة مع معلومات الاتصال
        public virtual ContactInfo ContactInfo { get; set; }

        // === حقول التدريب والمشرف (التي كانت تسبب الأخطاء) ===
        [Display(Name = "المحامي المشرف")]
        public int? SupervisorId { get; set; }

        [ForeignKey("SupervisorId")]
        public virtual GraduateApplication Supervisor { get; set; } // علاقة ذاتية تشير إلى المحامي المدرب

        [Display(Name = "رقم العضوية")]
        [StringLength(50)]
        public string MembershipId { get; set; }

        [Display(Name = "تاريخ بدء التدريب")]
        [DataType(DataType.Date)]
        public DateTime? TrainingStartDate { get; set; }

        [Display(Name = "تاريخ بدء المزاولة")]
        [DataType(DataType.Date)]
        public DateTime? PracticeStartDate { get; set; }

        // === البيانات البنكية (التي كانت تسبب الأخطاء) ===
        [Display(Name = "اسم البنك")]
        [StringLength(100)]
        public string BankName { get; set; }

        [Display(Name = "فرع البنك")]
        [StringLength(100)]
        public string BankBranch { get; set; }

        [Display(Name = "رقم الحساب")]
        [StringLength(50)]
        public string AccountNumber { get; set; }

        [Display(Name = "الآيبان (IBAN)")]
        [StringLength(50)]
        public string Iban { get; set; }

        // === حقول إضافية ===
        [Display(Name = "معرف دردشة تليجرام")]
        public long? TelegramChatId { get; set; }

        [Display(Name = "الرقم المتسلسل")]
        [StringLength(20)]
        public string TraineeSerialNo { get; set; }

        [Display(Name = "الملاحظات والنواقص")]
        public string Notes { get; set; }

        // === مسارات نماذج دورة العمل (Workflow) ===
        [Display(Name = "مسار نموذج موافقة المشرف")]
        [StringLength(500)]
        public string SupervisorApprovalPath { get; set; } // يُرفع في المرحلة الثانية

        [Display(Name = "مسار نموذج التدريب الشامل")]
        [StringLength(500)]
        public string FinalTrainingFormPath { get; set; } // (الـ 7 صفحات) يُرفع في المرحلة الثالثة
        // === بيانات التدريب والمزاولة ===
        [Display(Name = "تاريخ نهاية التدريب")]
        [DataType(DataType.Date)]
        public DateTime? TrainingEndDate { get; set; }

        // === بيانات المكتب المهنية ===
        [Display(Name = "اسم المكتب")]
        [StringLength(200)]
        public string OfficeName { get; set; }

        [Display(Name = "مدينة المكتب")]
        [StringLength(100)]
        public string OfficeCity { get; set; }

        [Display(Name = "شارع المكتب")]
        [StringLength(200)]
        public string OfficeStreet { get; set; }

        [Display(Name = "هاتف المكتب")]
        [StringLength(50)]
        public string OfficePhone { get; set; }

        [Display(Name = "جوال المكتب")]
        [StringLength(50)]
        public string OfficeMobile { get; set; }

        // ==========================================
        // === بيانات حالة الوفاة (التي تسببت بالخطأ) ===
        // ==========================================
        [Display(Name = "تاريخ الوفاة")]
        [DataType(DataType.Date)]
        public DateTime? DeathDate { get; set; }

        [Display(Name = "ملاحظات وتفاصيل الوفاة")]
        public string DeathNotes { get; set; }

        [Display(Name = "إيقاف المطالبات المالية المستقبلية")]
        public bool StopFutureBilling { get; set; } = false;
        // === العلاقات مع المرفقات والمؤهلات ===
        public virtual ICollection<Qualification> Qualifications { get; set; }
        public virtual ICollection<Attachment> Attachments { get; set; }
    }
}