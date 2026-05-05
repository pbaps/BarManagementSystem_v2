using BarManagementSystem_v2.Models.HR;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models.HR
{
    // ==========================================
    // 1. جدول الإعدادات: أنواع الإجازات
    // ==========================================
    [Table("HR_LeaveTypes")]
    public class LeaveType
    {
        [Key]
        public int Id { get; set; }

        [Required, Display(Name = "نوع الإجازة")]
        public string Name { get; set; } // سنوية، مرضية، طارئة، أمومة، حج...

        [Display(Name = "عدد الأيام الافتراضي (للعرض/للتذكير)")]
        public int DefaultDays { get; set; }

        [Display(Name = "نسبة الدفع %")]
        public decimal PayPercentage { get; set; } = 100; // 100% مدفوعة، 50% نصف راتب، 0% بدون راتب

        [Display(Name = "هل تخصم من الرصيد السنوي؟")]
        public bool DeductsFromAnnualLeave { get; set; } // مثال: الإجازة الطارئة = True، إجازة الوفاة = False

        [Display(Name = "تتطلب تقرير طبي/مرفق؟")]
        public bool RequiresAttachment { get; set; }
    }

    // ==========================================
    // 2. أرصدة الإجازات السنوية لكل موظف
    // ==========================================
    [Table("HR_EmployeeLeaveBalances")]
    public class EmployeeLeaveBalance
    {
        [Key]
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        public int Year { get; set; }

        [Display(Name = "الرصيد المستحق لهذا العام")]
        public decimal EarnedDays { get; set; } // سيتم حسابها آلياً (15 يوم أو 21 يوم حسب سنوات الخدمة)

        [Display(Name = "الرصيد المرحّل من العام الماضي")]
        public decimal CarriedOverDays { get; set; } // يسقط بنهاية السنة الثانية

        [Display(Name = "الأيام المستهلكة")]
        public decimal UsedDays { get; set; }

        [Display(Name = "إجمالي الرصيد المتبقي")]
        public decimal RemainingDays => (EarnedDays + CarriedOverDays) - UsedDays;
    }

    // ==========================================
    // 3. سجل طلبات وحركات الإجازات
    // ==========================================
    [Table("HR_LeaveRequests")]
    public class LeaveRequest
    {
        [Key]
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        public int LeaveTypeId { get; set; }
        [ForeignKey("LeaveTypeId")]
        public virtual LeaveType LeaveType { get; set; }

        [Required, Display(Name = "من تاريخ")]
        public DateTime StartDate { get; set; }

        [Required, Display(Name = "إلى تاريخ")]
        public DateTime EndDate { get; set; }

        [Display(Name = "إجمالي أيام الإجازة")]
        public int TotalDays { get; set; } // يجب استثناء أيام الجمعة والإجازات الرسمية من هذا الرقم برمجياً

        [Display(Name = "تاريخ العودة للعمل")]
        public DateTime? ReturnDate { get; set; }

        public string Notes { get; set; }
        public string AttachmentPath { get; set; } // للتقرير الطبي أو شهادة الوفاة إلخ

        [Display(Name = "حالة الطلب")]
        public string Status { get; set; } = "قيد المراجعة"; // قيد المراجعة، معتمدة، مرفوضة
    }

    // ==========================================
    // 4. روزنامة الإجازات الرسمية (قرارات مجلس الوزراء)
    // ==========================================
    [Table("HR_OfficialHolidays")]
    public class OfficialHoliday
    {
        [Key]
        public int Id { get; set; }

        [Required, Display(Name = "المناسبة")]
        public string OccasionName { get; set; } // عيد الفطر، المولد النبوي، يوم الاستقلال...

        [Required, Display(Name = "تاريخ العطلة")]
        public DateTime HolidayDate { get; set; }

        [Display(Name = "تعتبر مدفوعة الأجر")]
        public bool IsPaid { get; set; } = true;
    }
}