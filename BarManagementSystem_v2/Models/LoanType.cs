using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("LoanTypes")]
    public class LoanType
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم القرض مطلوب")]
        [StringLength(100)]
        [Display(Name = "نوع القرض")]
        public string Name { get; set; }

        [Display(Name = "الحد الأقصى للمبلغ")]
        public decimal MaxAmount { get; set; }

        [Display(Name = "الحد الأقصى لعدد الأقساط")]
        public int MaxInstallments { get; set; }

        // الحساب البنكي الافتراضي الذي سيتم تحصيل أقساط هذا القرض عليه
        public int? BankAccountForRepaymentId { get; set; }

        [ForeignKey("BankAccountForRepaymentId")]
        public virtual BankAccount BankAccount { get; set; }

        public bool IsActive { get; set; } = true;

        public virtual ICollection<LoanApplication> LoanApplications { get; set; }
    }
}