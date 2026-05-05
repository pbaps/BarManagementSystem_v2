using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    public class AdvocateLedger
    {
        [Key]
        public int Id { get; set; }

        // 💡 الربط المباشر مع موديل المحامي/الخريج الموجود لديك
        [Required]
        public int AdvocateId { get; set; }
        [ForeignKey("AdvocateId")]
        public virtual GraduateApplication Advocate { get; set; }

        [Required]
        public DateTime TransactionDate { get; set; }

        // نوع الحركة: (رسوم مزاولة، تصديق عقد، قسط قرض، غرامة تأخير...)
        [Required]
        [StringLength(100)]
        public string TransactionType { get; set; }

        // مبالغ مستحقة على المحامي لصالح النقابة (عليه)
      ///  [Column(TypeName = "decimal(18,2)")]
        public decimal Debit { get; set; }

        // مبالغ مدفوعة من المحامي أو إيرادات لصالحه (له)
      ///  [Column(TypeName = "decimal(18,2)")]
        public decimal Credit { get; set; }

        [StringLength(255)]
        public string Description { get; set; }

        // رقم المرجع (مثل: رقم الإيصال، رقم العقد المصدق)
        [StringLength(50)]
        public string ReferenceNumber { get; set; }

        [StringLength(100)]
        public string CreatedBy { get; set; }
    }
}