using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    public class BankAccount
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string BankName { get; set; }

        [Required, StringLength(100)]
        public string AccountName { get; set; }

        [Required, StringLength(50)]
        public string AccountNumber { get; set; }

        [StringLength(50)]
        public string Iban { get; set; }

        public int? RelatedAccountId { get; set; }
        [ForeignKey("RelatedAccountId")]
        public virtual Account RelatedAccount { get; set; }

      
        public int CurrencyId { get; set; }
        [ForeignKey("CurrencyId")]
        public virtual Currency Currency { get; set; }

        public bool IsActive { get; set; } = true;
    }
}