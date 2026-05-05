using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("StampSales")]
    public class StampSale
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "رقم الطابع")]
        [Index("IX_StampSale_StampId", IsUnique = true)]
        public int StampId { get; set; }
        [ForeignKey("StampId")]
        public virtual Stamp Stamp { get; set; }

        [Required]
        [Display(Name = "المتعهد البائع")]
        public int ContractorId { get; set; }
        [ForeignKey("ContractorId")]
        public virtual StampContractor Contractor { get; set; }

        [Display(Name = "تاريخ البيع")]
        public DateTime SaleDate { get; set; }

        // --- بيانات المحامي المشتري ---
        [Display(Name = "ملف المحامي")]
        public int? GraduateApplicationId { get; set; }
        [ForeignKey("GraduateApplicationId")]
        public virtual GraduateApplication Lawyer { get; set; }

        [Required(ErrorMessage = "رقم العضوية/الهوية مطلوب")]
        [Display(Name = "رقم هوية/عضوية المحامي")]
        public string LawyerMembershipId { get; set; }

        [Required(ErrorMessage = "اسم المحامي مطلوب")]
        [Display(Name = "اسم المحامي")]
        public string LawyerName { get; set; }

        // --- بيانات البنك الخاصة بالمحامي (تُنسخ وقت البيع لتثبيتها) ---
        [Display(Name = "اسم البنك")]
        [StringLength(100)]
        public string LawyerBankName { get; set; }

        [Display(Name = "فرع البنك")]
        [StringLength(100)]
        public string LawyerBankBranch { get; set; }

        [Display(Name = "رقم الحساب")]
        [StringLength(50)]
        public string LawyerAccountNumber { get; set; }

        [Display(Name = "رقم الآيبان (IBAN)")]
        [StringLength(50)]
        public string LawyerIban { get; set; }

        // --- بيانات مالية (تُحسب آلياً) ---
        [Display(Name = "قيمة الطابع")]
        public decimal StampValue { get; set; }

        [Display(Name = "حصة المحامي")]
        public decimal AmountToLawyer { get; set; }

        [Display(Name = "حصة النقابة")]
        public decimal AmountToBar { get; set; }

        // --- حالة التسوية والبنك ---
        [Display(Name = "هل تم الصرف للمحامي؟")]
        public bool IsPaidToLawyer { get; set; }

        [Display(Name = "تاريخ الإرسال للبنك")]
        public DateTime? BankSendDate { get; set; }

        [Required]
        [Display(Name = "معاملة محجوزة؟")]
        [DefaultValue(false)]
        public bool IsOnHold { get; set; } = false;

        [Display(Name = "سبب الحجز")]
        [StringLength(500)]
        public string HoldReason { get; set; }

        // --- بيانات الموظف المدخل ---
        // 💡 تم تحويل User ID إلى string ليتوافق مع نظام Identity الافتراضي إذا كنت تستخدمه، 
        // أو يمكنك إعادته إلى int إذا كان جدول Users لديك يعتمد على أرقام.
        [Required]
        public string RecordedByUserId { get; set; }

        [Required]
        public string RecordedByUserName { get; set; }
    }
}