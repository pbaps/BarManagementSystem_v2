using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models.HR
{
    [Table("HR_Employees")]
    public class Employee
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(150), Display(Name = "الاسم الرباعي")]
        public string FullName { get; set; }

        [Required, StringLength(20), Display(Name = "رقم الهوية")]
        public string NationalId { get; set; }

        [Display(Name = "الصورة الشخصية")]
        public string PhotoPath { get; set; }

        [Display(Name = "تاريخ الميلاد")]
        public DateTime? DateOfBirth { get; set; }

        [Required, Display(Name = "تاريخ الالتحاق بالعمل")]
        public DateTime JoinDate { get; set; }

        [Display(Name = "القسم / الدائرة")]
        public string Department { get; set; }

        [Display(Name = "فرع النقابة")]
        public string Branch { get; set; }

        [Required, Display(Name = "حالة الموظف")]
        public string Status { get; set; } // (على رأس عمله، عقد، مؤقت، تطوع، متقاعد، مستقيل)

        // --- البيانات المالية والبنكية ---
        [Required, Display(Name = "الراتب الأساسي")]
        public decimal BasicSalary { get; set; }

        [Display(Name = "نوع الحساب")]
        public string AccountType { get; set; } // (حساب بنكي، محفظة إلكترونية)

        [Display(Name = "اسم البنك / المحفظة")]
        public string BankName { get; set; }

        [Display(Name = "الفرع")]
        public string BankBranch { get; set; }

        [Display(Name = "رقم الحساب")]
        public string AccountNumber { get; set; }

        [Display(Name = "رقم الآيبان (IBAN)")]
        public string IBAN { get; set; }

        // العلاوة السنوية (نسبة مئوية)
        [Display(Name = "نسبة العلاوة السنوية %")]
        public decimal AnnualIncrementPercentage { get; set; } = 0;

 

        // --- العلاقات (العلاوات، الخصومات، المؤهلات، المسميات) ---
        public virtual ICollection<EmployeeJobTitle> JobTitles { get; set; } = new List<EmployeeJobTitle>();
        public virtual ICollection<EmployeeQualification> Qualifications { get; set; } = new List<EmployeeQualification>();
        public virtual ICollection<EmployeeAllowance> Allowances { get; set; } = new List<EmployeeAllowance>();
        public virtual ICollection<EmployeeDeduction> Deductions { get; set; } = new List<EmployeeDeduction>();
    }

    [Table("HR_EmployeeJobTitles")]
    public class EmployeeJobTitle
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [Required, Display(Name = "المسمى الوظيفي")]
        public string TitleName { get; set; }
        public bool IsPrimary { get; set; } // تحديد المسمى الرئيسي
    }

    [Table("HR_EmployeeQualifications")]
    public class EmployeeQualification
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [Required, Display(Name = "الدرجة العلمية")]
        public string Degree { get; set; } // بكالوريوس، ماجستير، إلخ

        [Required, Display(Name = "التخصص")]
        public string Major { get; set; }

        [Required, Display(Name = "الجامعة")]
        public string University { get; set; }

        [Display(Name = "مسار المرفق (الشهادة)")]
        public string AttachmentPath { get; set; }
    }
}