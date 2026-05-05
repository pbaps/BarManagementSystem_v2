using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models // 💡 تم تصحيح مساحة الأسماء هنا
{
    // ==========================================
    // 1. الجداول المساعدة (Lookup Tables)
    // ==========================================
    [Table("ContractExemptionReasons")]
    public class ContractExemptionReason
    {
        [Key]
        public int Id { get; set; }
        [Required]
        [Display(Name = "سبب الإعفاء")]
        [StringLength(200)]
        public string Reason { get; set; }
    }

    [Table("MinorRelationships")]
    public class MinorRelationship
    {
        [Key]
        public int Id { get; set; }
        [Required]
        [Display(Name = "صلة القرابة بالقاصر")]
        [StringLength(100)]
        public string Name { get; set; }
    }

    [Table("PartyRoles")]
    public class PartyRole
    {
        [Key]
        public int Id { get; set; }
        [Required]
        [Display(Name = "صفة الطرف في العقد")]
        [StringLength(100)]
        public string Name { get; set; }
    }

    [Table("Provinces")]
    public class Province
    {
        [Key]
        public int Id { get; set; }
        [Required]
        [Display(Name = "المحافظة")]
        [StringLength(100)]
        public string Name { get; set; }
    }

    [Table("ContractTypes")]
    public class ContractType
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم نوع العقد مطلوب")]
        [Display(Name = "نوع العقد")]
        [StringLength(200)]
        public string Name { get; set; }

        [Required]
        [Display(Name = "العملة")]
        public int CurrencyId { get; set; }
        [ForeignKey("CurrencyId")]
        public virtual Currency Currency { get; set; }

        // =====================================
        // 1. قاعدة احتساب الرسوم (Fee Rules)
        // =====================================
        [Display(Name = "الرسم الأساسي المقطوع (أو الحد الأدنى)")]
        public decimal BaseFee { get; set; } // يُحصل دائماً (مثلاً 50 شيكل)

        [Display(Name = "هل يضاف نسبة من قيمة العقد؟")]
        public bool HasRelativeFee { get; set; } = false;

        [Display(Name = "نسبة الإضافة (مثال: 0.005 يعني نصف بالمئة)")]
        public decimal? RelativeFeePercentage { get; set; }

        // =====================================
        // 2. قاعدة توزيع الحصص (Split Rules)
        // =====================================
        [Display(Name = "هل توزيع الحصص يتم بنسبة مئوية؟ (إذا لا، فهو مبلغ مقطوع)")]
        public bool IsPercentageSplit { get; set; } = false;

        // مبالغ مقطوعة (تُستخدم إذا IsPercentageSplit = false)
        [Display(Name = "حصة المحامي (مبلغ)")]
        public decimal? LawyerAmount { get; set; }
        [Display(Name = "حصة النقابة (مبلغ)")]
        public decimal? BarAmount { get; set; }

        // نسب مئوية (تُستخدم إذا IsPercentageSplit = true)
        [Display(Name = "حصة المحامي (نسبة مثال: 0.60)")]
        public decimal? LawyerPercentage { get; set; }
        [Display(Name = "حصة النقابة (نسبة مثال: 0.40)")]
        public decimal? BarPercentage { get; set; }
    }

    // ==========================================
    // 2. جدول المعاملة الرئيسي والأطراف
    // ==========================================
    [Table("ContractTransactions")]
    public class ContractTransaction
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "تاريخ المعاملة")]
        [DataType(DataType.Date)]
        public DateTime TransactionDate { get; set; } = DateTime.Now;

        [Required]
        [Display(Name = "المحامي")]
        public int LawyerId { get; set; }
        [ForeignKey("LawyerId")]
        public virtual GraduateApplication Lawyer { get; set; }

        [Required]
        [Display(Name = "نوع العقد")]
        public int ContractTypeId { get; set; }
        [ForeignKey("ContractTypeId")]
        public virtual ContractType ContractType { get; set; }

        [Required]
        [Display(Name = "الرسوم النهائية")]
        public decimal FinalFee { get; set; }

        [Display(Name = "قيمة العقد المصرح بها")]
        public decimal DeclaredValue { get; set; }

        [Required]
        [Display(Name = "معفى من الرسوم")]
        public bool IsExempt { get; set; } = false;

        [Display(Name = "سبب الإعفاء")]
        public int? ExemptionReasonId { get; set; }
        [ForeignKey("ExemptionReasonId")]
        public virtual ContractExemptionReason ExemptionReason { get; set; }

        [Display(Name = "ملاحظات")]
        [DataType(DataType.MultilineText)]
        public string Notes { get; set; }

        [Display(Name = "تاريخ التصديق الفعلي")]
        [DataType(DataType.Date)]
        public DateTime? CertificationDate { get; set; }

        [Required]
        [Display(Name = "الموظف المدخل")]
        public int EmployeeId { get; set; }
        [ForeignKey("EmployeeId")]
        public virtual User Employee { get; set; }

        [Display(Name = "مسار العقد المصدق")]
        [StringLength(500)]
        public string ScannedContractPath { get; set; }

        [Required]
        [Display(Name = "حالة المعاملة")]
        [StringLength(100)]
        public string Status { get; set; }

        [Display(Name = "قسيمة الدفع")]
        public int? PaymentVoucherId { get; set; }
        [ForeignKey("PaymentVoucherId")]
        public virtual PaymentVoucher PaymentVoucher { get; set; }

        [Display(Name = "الموكل يوقع عن نفسه أيضاً")]
        public bool IsActingForSelf { get; set; } = true;

        [Display(Name = "صفة الموكل (في حال التوقيع عن الغير)")]
        [StringLength(250)]
        public string AgentLegalCapacity { get; set; }

        [Display(Name = "نصيب المحامي المالي (موثق)")]
        public decimal LawyerShareAmount { get; set; }

        [Display(Name = "نصيب النقابة المالي (موثق)")]
        public decimal BarShareAmount { get; set; }

        public virtual ICollection<TransactionParty> Parties { get; set; }
        public virtual ICollection<PassportMinor> Minors { get; set; }

        public ContractTransaction()
        {
            Parties = new HashSet<TransactionParty>();
            Minors = new HashSet<PassportMinor>();
        }
    }

    [Table("TransactionParties")]
    public class TransactionParty
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ContractTransactionId { get; set; }
        [ForeignKey("ContractTransactionId")]
        public virtual ContractTransaction ContractTransaction { get; set; }

        [Required]
        [Display(Name = "نوع الطرف")]
        public int PartyType { get; set; }

        [Required]
        [Display(Name = "اسم الطرف")]
        [StringLength(200)]
        public string PartyName { get; set; }

        [Required]
        [Display(Name = "رقم الهوية")]
        [StringLength(50)]
        public string PartyIDNumber { get; set; }

        [Required]
        [Display(Name = "المحافظة")]
        public int ProvinceId { get; set; }
        [ForeignKey("ProvinceId")]
        public virtual Province Province { get; set; }

        [Required]
        [Display(Name = "صفة الطرف")]
        public int PartyRoleId { get; set; }
        [ForeignKey("PartyRoleId")]
        public virtual PartyRole PartyRole { get; set; }
    }

    [Table("PassportMinors")]
    public class PassportMinor
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ContractTransactionId { get; set; }
        [ForeignKey("ContractTransactionId")]
        public virtual ContractTransaction ContractTransaction { get; set; }

        [Required]
        [Display(Name = "اسم القاصر")]
        [StringLength(200)]
        public string MinorName { get; set; }

        [Required]
        [Display(Name = "رقم هوية القاصر")]
        [StringLength(50)]
        public string MinorIDNumber { get; set; }

        [Required]
        [Display(Name = "صفة القاصر")]
        public int MinorRelationshipId { get; set; }
        [ForeignKey("MinorRelationshipId")]
        public virtual MinorRelationship MinorRelationship { get; set; }
    }
}