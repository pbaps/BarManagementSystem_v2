using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("ExamApplications")]
    public class ExamApplication
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "الاسم الكامل")]
        [StringLength(200)]
        public string FullName { get; set; }

        [Required]
        [Display(Name = "رقم الهوية")]
        [StringLength(50)]
        [Index(IsUnique = true)] // يمنع تكرار رقم الهوية
        public string NationalIdNumber { get; set; }

        [Required]
        [Display(Name = "تاريخ الميلاد")]
        public DateTime BirthDate { get; set; }

        // العلاقة مع الجنس
        [Required]
        public int GenderId { get; set; }
        [ForeignKey("GenderId")]
        public virtual Gender Gender { get; set; }

        [Required]
        [StringLength(20)]
        public string MobileNumber { get; set; }

        [StringLength(20)]
        public string WhatsAppNumber { get; set; }

        [Required]
        [StringLength(100)]
        public string Email { get; set; }

        // مسارات المرفقات
        public string HighSchoolCertificatePath { get; set; }
        public string BachelorCertificatePath { get; set; }
        public string PersonalIdPath { get; set; }

        // بيانات النظام
        public DateTime ApplicationDate { get; set; } = DateTime.Now;

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "قيد المراجعة"; // قيد المراجعة، مقبول للامتحان، مرفوض

        public string RejectionReason { get; set; }
        [Display(Name = "سبب الاستثناء")]
        public string ExceptionReason { get; set; }

        // بيانات الامتحان (تعبأ لاحقاً)
        public double? ExamScore { get; set; }
        public string ExamResult { get; set; }

        // بيانات إضافية (تليجرام وحساب النظام)
        public long? TelegramChatId { get; set; }
        public bool IsAccountCreated { get; set; } = false;

        [StringLength(256)]
        public string TemporaryPassword { get; set; }

        [Display(Name = "ملاحظات الإدارة / سبب الرفض")]
        public string Notes { get; set; }

        // العلاقة مع المؤهلات
        public virtual ICollection<ExamQualification> Qualifications { get; set; }
    }
}