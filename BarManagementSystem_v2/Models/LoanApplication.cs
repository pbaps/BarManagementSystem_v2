using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("LoanApplications")]
    public class LoanApplication
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "المحامي المستفيد")]
        public int LawyerId { get; set; }

        [ForeignKey("LawyerId")]
        public virtual GraduateApplication Lawyer { get; set; } // GraduateApplication هو جدول المحامين الأساسي

        [Required]
        [Display(Name = "نوع القرض")]
        public int LoanTypeId { get; set; }

        [ForeignKey("LoanTypeId")]
        public virtual LoanType LoanType { get; set; }

        [Required]
        [Display(Name = "مبلغ القرض")]
        public decimal Amount { get; set; }

        [Required]
        [Display(Name = "عدد الأقساط")]
        public int InstallmentCount { get; set; }

        [Display(Name = "تاريخ الطلب")]
        public DateTime ApplicationDate { get; set; }

        [Display(Name = "تاريخ بداية الاستقطاع")]
        public DateTime StartDate { get; set; }

        public string Notes { get; set; }

        [StringLength(50)]
        [Display(Name = "حالة الطلب")]
        public string Status { get; set; } = "جديد";

        [Display(Name = "تم الصرف؟")]
        public bool IsDisbursed { get; set; } = false;

        [Display(Name = "تاريخ الصرف")]
        public DateTime? DisbursementDate { get; set; }

        // مسارات الملفات المرفوعة (Scanned Documents)
        public string ApplicationFormPath { get; set; }
        public string CouncilApprovalPath { get; set; }
        public string MainPromissoryNotePath { get; set; }
        public string DebtBondPath { get; set; }

        public virtual ICollection<Guarantor> Guarantors { get; set; }
        public virtual ICollection<LoanInstallment> Installments { get; set; }
 
        // أضف هذه الحقول لكلاس LoanApplication
        public string LoanReason { get; set; } // سبب القرض
        public string Governorate { get; set; } // المحافظة المقدم فيها الطلب
    }
}