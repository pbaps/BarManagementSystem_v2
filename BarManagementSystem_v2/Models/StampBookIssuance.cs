using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("StampBookIssuances")]
    public class StampBookIssuance
    {
        [Key]
        public int Id { get; set; }

        public int ContractorId { get; set; }
        [ForeignKey("ContractorId")]
        public virtual StampContractor Contractor { get; set; }

        public int StampBookId { get; set; }
        [ForeignKey("StampBookId")]
        public virtual StampBook StampBook { get; set; }

        public int PaymentVoucherId { get; set; }
        [ForeignKey("PaymentVoucherId")]
        public virtual PaymentVoucher PaymentVoucher { get; set; }

        public DateTime IssuanceDate { get; set; }
    }
}