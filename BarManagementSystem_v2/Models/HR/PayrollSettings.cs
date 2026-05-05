using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models.HR
{
    // جدول ثوابت أنواع البدلات والعلاوات
    [Table("HR_AllowanceTypes")]
    public class AllowanceType
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string Name { get; set; } // زوجة، أبناء، إشراف، رئيس قسم، طبيعة عمل، مؤهل عالي...

        // السحر هنا: هل هذه العلاوة تدخل في حساب العلاوة السنوية؟
        [Display(Name = "تخضع لحساب العلاوة السنوية")]
        public bool IsSubjectToAnnualIncrement { get; set; } = false;
    }

    // علاوات الموظف المخصصة له
    [Table("HR_EmployeeAllowances")]
    public class EmployeeAllowance
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        public int AllowanceTypeId { get; set; }
        [ForeignKey("AllowanceTypeId")]
        public virtual AllowanceType AllowanceType { get; set; }

        public decimal Amount { get; set; }
        public string Notes { get; set; }
    }

    // الخصومات الثابتة (تأمين، ضريبة...)
    [Table("HR_EmployeeDeductions")]
    public class EmployeeDeduction
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [Required]
        public string DeductionName { get; set; }
        public decimal Amount { get; set; }
    }

    // سلف الموظفين
    [Table("HR_EmployeeAdvances")]
    public class EmployeeAdvance
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [Display(Name = "تاريخ السلفة")]
        public DateTime RequestDate { get; set; }

        [Display(Name = "إجمالي السلفة")]
        public decimal TotalAmount { get; set; }

        [Display(Name = "القسط الشهري")]
        public decimal MonthlyInstallment { get; set; }

        [Display(Name = "الرصيد المتبقي")]
        public decimal RemainingBalance { get; set; }

        public bool IsPaidOff => RemainingBalance <= 0;
    }
}