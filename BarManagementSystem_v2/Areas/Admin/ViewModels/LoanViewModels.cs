using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class LoanApplicationViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "رقم هوية/عضوية المحامي مطلوب")]
        [Display(Name = "هوية/عضوية المحامي")]
        public string LawyerIdentifier { get; set; }

        public string LawyerName { get; set; } // للعرض فقط في التعديل

        [Required(ErrorMessage = "الرجاء اختيار نوع القرض")]
        [Display(Name = "نوع القرض")]
        public int LoanTypeId { get; set; }

        public SelectList LoanTypesList { get; set; }

        [Required(ErrorMessage = "المبلغ مطلوب")]
        [Display(Name = "مبلغ القرض")]
        [Range(1, 100000, ErrorMessage = "المبلغ غير منطقي")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "عدد الأقساط مطلوب")]
        [Display(Name = "عدد الأقساط")]
        [Range(1, 120, ErrorMessage = "عدد الأقساط يجب أن يكون بين 1 و 120")]
        public int InstallmentCount { get; set; }

        [Display(Name = "تاريخ الطلب")]
        public DateTime ApplicationDate { get; set; }

        [Display(Name = "تاريخ بداية السداد")]
        public DateTime StartDate { get; set; }

        [Display(Name = "ملاحظات")]
        public string Notes { get; set; }

        [Display(Name = "سبب القرض")]
        public string LoanReason { get; set; }

        [Display(Name = "المحافظة")]
        public string Governorate { get; set; }

        // قائمة الكفلاء ليتم إدخالهم ديناميكياً من الواجهة
        public List<GuarantorViewModel> Guarantors { get; set; } = new List<GuarantorViewModel>();
    }

    public class GuarantorViewModel
    {
        public string GuarantorType { get; set; } // "Lawyer" أو "External"

        // بيانات المحامي الكفيل
        public string LawyerIdentifier { get; set; }
        public bool IsOverride { get; set; }

        // بيانات الكفيل الخارجي (الأساسية)
        public string ExternalName { get; set; }
        public string ExternalIdNumber { get; set; }
        public string JobTitle { get; set; }
        public string Workplace { get; set; }
        public string WorkplaceEmployeeId { get; set; }
        public decimal? NetSalary { get; set; }
        public string BankName { get; set; }
        public string BankAccountNumber { get; set; }

        // 💡 الحقول الجديدة الإضافية لتطابق النماذج الورقية
        public DateTime? BirthDate { get; set; }
        public string MobileNumber { get; set; }
        public decimal? BasicSalary { get; set; }
        public string HomeAddress { get; set; }
        public DateTime? EmploymentDate { get; set; }
    }

    // =======================================================
    // الكلاسات الخاصة بتحصيل الأقساط وطباعة الإيصالات
    // =======================================================

    public class CreateLoanReceiptViewModel
    {
        public int InstallmentId { get; set; }
        public int VoucherId { get; set; }
        public string LawyerName { get; set; }
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "تاريخ السداد مطلوب")]
        [Display(Name = "تاريخ الدفع")]
        public DateTime BankPaymentDate { get; set; }

        [Display(Name = "رقم الإيصال البنكي (إن وجد)")]
        public string BankReceiptNumber { get; set; }

        [Required(ErrorMessage = "البيان المحاسبي مطلوب")]
        [Display(Name = "البيان المحاسبي")]
        public string Description { get; set; }
    }

    public class PrintLoanReceiptViewModel
    {
        public int ReceiptId { get; set; }
        public string ReceiptFullNumber { get; set; }
        public DateTime PaymentDate { get; set; }
        public string BankReceiptNumber { get; set; }
        public int LoanId { get; set; }
        public string LoanTypeName { get; set; }
        public int InstallmentNumber { get; set; }
        public string LawyerName { get; set; }
        public string EmployeeName { get; set; }
        public decimal AmountPaid { get; set; }
        public string CurrencySymbol { get; set; }
        public string AmountInWords { get; set; }
    }
}