using BarManagementSystem_v2.Models; // 💡 بدلاً من BarManegment.Models
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels // 💡 بدلاً من BarManegment
{
    public class ContractTransactionViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "تاريخ المعاملة مطلوب")]
        [Display(Name = "تاريخ المعاملة")]
        [DataType(DataType.Date)]
        public DateTime TransactionDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "معرف المحامي مطلوب")]
        [Display(Name = "معرف المحامي (رقم الهوية أو العضوية)")]
        public string LawyerIdentifier { get; set; }

        [Required(ErrorMessage = "نوع العقد مطلوب")]
        [Display(Name = "نوع العقد")]
        public int ContractTypeId { get; set; }

        [Display(Name = "قيمة العقد (للحساب النسبي)")]
        public decimal ContractValue { get; set; }

        [Display(Name = "الرسوم النهائية")]
        public decimal FinalFee { get; set; }

        [Display(Name = "معفى من الرسوم")]
        public bool IsExempt { get; set; }

        [Display(Name = "سبب الإعفاء")]
        public int? ExemptionReasonId { get; set; }

        [Display(Name = "ملاحظات")]
        [DataType(DataType.MultilineText)]
        public string Notes { get; set; }

        [Display(Name = "الموكل يوقع عن نفسه أيضاً")]
        public bool IsActingForSelf { get; set; } = true;

        [Display(Name = "صفة الموكل")]
        public string AgentLegalCapacity { get; set; }

        public List<TransactionPartyViewModel> Parties { get; set; } = new List<TransactionPartyViewModel>();
        public List<PassportMinorViewModel> Minors { get; set; } = new List<PassportMinorViewModel>();
    }

    public class TransactionPartyViewModel
    {
        [Required]
        public int PartyType { get; set; }

        [Required(ErrorMessage = "الاسم مطلوب")]
        [StringLength(200)]
        public string PartyName { get; set; }

        [Required(ErrorMessage = "الهوية مطلوبة")]
        [StringLength(50)]
        public string PartyIDNumber { get; set; }

        [Required]
        public int ProvinceId { get; set; }

        [Required]
        public int PartyRoleId { get; set; }
    }

    public class PassportMinorViewModel
    {
        [Required(ErrorMessage = "اسم القاصر مطلوب")]
        [StringLength(200)]
        public string MinorName { get; set; }

        [Required(ErrorMessage = "هوية القاصر مطلوبة")]
        [StringLength(50)]
        public string MinorIDNumber { get; set; }

        [Required(ErrorMessage = "صلة القرابة مطلوبة")]
        public int MinorRelationshipId { get; set; }
    }

    // 💡 كلاس الطباعة الذي كان مفقوداً ويسبب خطأ 404
    public class ContractPrintViewModel
    {
        public int TransactionId { get; set; }
        public DateTime TransactionDate { get; set; }
        public string LawyerName { get; set; }
        public string LawyerMembershipId { get; set; }
        public string ContractTypeName { get; set; }
        public string EmployeeName { get; set; }
        public int VoucherId { get; set; }
        public decimal TotalAmount { get; set; }
        public string TotalAmountInWords { get; set; }
        public string CurrencySymbol { get; set; }
        public string ReceiptFullNumber { get; set; }
        public DateTime? PaymentDate { get; set; }
        public string BankReceiptNumber { get; set; }

        public bool IsActingForSelf { get; set; }
        public string AgentLegalCapacity { get; set; }

        public List<BarManagementSystem_v2.Models.TransactionParty> Parties { get; set; }
        public List<BarManagementSystem_v2.Models.PassportMinor> Minors { get; set; }
        public List<BarManagementSystem_v2.Models.VoucherDetail> Details { get; set; }
    }

}