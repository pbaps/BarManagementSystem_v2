using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    public class Account
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(50)]
        [Display(Name = "رقم الحساب")]
        public string Code { get; set; }

        [Required, StringLength(200)]
        [Display(Name = "اسم الحساب")]
        public string Name { get; set; }

        [Display(Name = "الحساب الأب")]
        public int? ParentAccountId { get; set; }
        [ForeignKey("ParentAccountId")]
        public virtual Account ParentAccount { get; set; }

        [Display(Name = "حساب حركي؟")]
        public bool IsTransactional { get; set; } = true; // false means it's a grouping account

        public virtual ICollection<Account> ChildAccounts { get; set; }
    }
}