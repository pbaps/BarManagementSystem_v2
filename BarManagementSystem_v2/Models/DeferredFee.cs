using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    public class DeferredFee
    {
        [Key]
        public int Id { get; set; }

        public int GraduateApplicationId { get; set; }
        [ForeignKey("GraduateApplicationId")]
        public virtual GraduateApplication GraduateApplication { get; set; }

        public int FeeTypeId { get; set; }
        [ForeignKey("FeeTypeId")]
        public virtual FeeType FeeType { get; set; }

        public decimal Amount { get; set; }
        public string Reason { get; set; }
        public DateTime DateDeferred { get; set; }
        public bool IsCharged { get; set; }
    }
}