using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models.HR
{
    // سجل الحضور والمغادرة بالـ GPS
    [Table("HR_AttendanceRecords")]
    public class AttendanceRecord
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        public DateTime Date { get; set; }
        public TimeSpan? CheckInTime { get; set; }
        public TimeSpan? CheckOutTime { get; set; }

        // تحديد الموقع الجغرافي
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        public string Status { get; set; } // حضور، غياب، إجازة، إذن
        public string Notes { get; set; }
        public string RegisteredBy { get; set; } // الموظف نفسه (تطبيق/موقع) أو الإدارة

 
    }

    // مسيّر الرواتب الرئيسي (رأس الشهر)
    [Table("HR_Payrolls")]
    public class Payroll
    {
        [Key]
        public int Id { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public DateTime GeneratedDate { get; set; }

        public decimal TotalGrossPay { get; set; } // إجمالي المستحقات للجميع
        public decimal TotalDeductions { get; set; } // إجمالي الاستقطاعات
        public decimal TotalNetPay { get; set; } // الصافي المحول للبنك

        public bool IsApproved { get; set; } = false;

        // القيد المحاسبي المركب الذي سيتولد
        public int? JournalEntryId { get; set; }
        [ForeignKey("JournalEntryId")]
        public virtual JournalEntry JournalEntry { get; set; }

        public virtual ICollection<PayrollDetail> Details { get; set; } = new List<PayrollDetail>();
    }

    // تفاصيل مسير راتب كل موظف (قسيمة الراتب)
    [Table("HR_PayrollDetails")]
    public class PayrollDetail
    {
        [Key]
        public int Id { get; set; }
        public int PayrollId { get; set; }
        [ForeignKey("PayrollId")]
        public virtual Payroll Payroll { get; set; }

        public int EmployeeId { get; set; }
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        public decimal BasicSalary { get; set; }
        public decimal TotalAllowances { get; set; } // يشمل العلاوة السنوية
        public decimal GrossPay => BasicSalary + TotalAllowances; // إجمالي المستحقات

        public decimal AbsenceDeduction { get; set; } // خصم الغياب آلياً
        public decimal FixedDeductions { get; set; } // تأمين/ضريبة
        public decimal AdvanceInstallmentDeduction { get; set; } // قسط السلفة
        public decimal TotalDeductions => AbsenceDeduction + FixedDeductions + AdvanceInstallmentDeduction; // إجمالي الخصم

        public decimal NetPay => GrossPay - TotalDeductions; // الصافي البنكي

        public string Notes { get; set; }
    }



    [Table("ExcuseRequests")]
    public class ExcuseRequest
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public DateTime ExcuseDate { get; set; }
        public TimeSpan StartTime { get; set; } // من الساعة
        public TimeSpan EndTime { get; set; }   // إلى الساعة
        public string Reason { get; set; }      // سبب الإذن
        public string Status { get; set; }      // قيد المراجعة، معتمد، مرفوض
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }
    }
}