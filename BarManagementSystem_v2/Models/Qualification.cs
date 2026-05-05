using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    public class Qualification
    {
        [Key]
        public int Id { get; set; }

        public int GraduateApplicationId { get; set; }
        [ForeignKey("GraduateApplicationId")]
        public virtual GraduateApplication GraduateApplication { get; set; }

        public int QualificationTypeId { get; set; }
        [ForeignKey("QualificationTypeId")]
        public virtual QualificationType QualificationType { get; set; }

        [Required, StringLength(200)]
        public string UniversityName { get; set; }

        [StringLength(100)]
        public string Faculty { get; set; }

        [StringLength(100)]
        public string Specialization { get; set; }

        public int GraduationYear { get; set; }

        public double? GradePercentage { get; set; }
    }
}