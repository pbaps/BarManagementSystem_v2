using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("Guarantors")]
    public class Guarantor
    {
        [Key]
        public int Id { get; set; }

        public int LoanApplicationId { get; set; }

        [ForeignKey("LoanApplicationId")]
        public virtual LoanApplication LoanApplication { get; set; }

        [Required]
        [StringLength(20)]
        [Display(Name = "نوع الكفيل")]
        public string GuarantorType { get; set; } // "Lawyer" أو "External"

        // 1. بيانات إذا كان الكفيل محامياً من النقابة
        public int? LawyerGuarantorId { get; set; }
        [ForeignKey("LawyerGuarantorId")]
        public virtual GraduateApplication LawyerGuarantor { get; set; }
        public bool IsOverride { get; set; } // تجاوز شروط الكفالة للمحامي إن تطلب الأمر

        // 2. بيانات إذا كان الكفيل خارجياً (موظف حكومي/قطاع خاص)
        public string ExternalName { get; set; }
        public string ExternalIdNumber { get; set; }
        public string JobTitle { get; set; }
        public string Workplace { get; set; }
        public string WorkplaceEmployeeId { get; set; }
        public decimal? NetSalary { get; set; }
        public string BankName { get; set; }
        public string BankAccountNumber { get; set; }

        // ملف نموذج الكفالة الموقع
        public string GuarantorFormScannedPath { get; set; }

        // في ملف Models/Guarantor.cs أضف ما يلي:
        // أضف هذه الحقول لكلاس Guarantor
        public DateTime? BirthDate { get; set; } // تاريخ ميلاد الكفيل
        public string MobileNumber { get; set; } // جوال الكفيل
        public string HomePhoneNumber { get; set; } // هاتف منزل الكفيل
        public string WorkPhoneNumber { get; set; } // هاتف عمل الكفيل
        public DateTime? EmploymentDate { get; set; } // تاريخ التعيين (الموجود في نموذج الكفالة بكلمة "من تاريخ")
        public decimal? BasicSalary { get; set; } // الراتب الأساسي
        public string HomeAddress { get; set; } // عنوان السكن الحالي للكفيل
    }
}