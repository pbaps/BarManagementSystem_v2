using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    public class ManualGrade
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int TraineeAnswerId { get; set; }

        [ForeignKey("TraineeAnswerId")]
        public virtual TraineeAnswer TraineeAnswer { get; set; }

        [Required]
        public int GraderId { get; set; }

        [ForeignKey("GraderId")]
        public virtual User Grader { get; set; }

        [MaxLength(50)]
        public string Status { get; set; } // أمثلة: "معين", "تم التصحيح"

        public double? Score { get; set; }

        public string Notes { get; set; }
    }
}