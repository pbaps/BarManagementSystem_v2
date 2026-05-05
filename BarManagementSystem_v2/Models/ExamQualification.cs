using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("ExamQualifications")]
    public class ExamQualification
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string QualificationType { get; set; } // "ثانوية عامة" أو "بكالوريوس"

        public string UniversityName { get; set; } // يترك فارغاً للثانوية
        public int GraduationYear { get; set; }
        public double GradePercentage { get; set; }

        // الربط مع الطلب الرئيسي
        public int ExamApplicationId { get; set; }

        [ForeignKey("ExamApplicationId")]
        public virtual ExamApplication ExamApplication { get; set; }
    }
}