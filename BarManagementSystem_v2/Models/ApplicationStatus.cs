using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("ApplicationStatuses")]
    public class ApplicationStatus
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Name { get; set; } // مثال: "محامي متدرب"، "محامي مزاول"

        // علاقة مع جدول المحامين/المتدربين (سننشئه في الخطوة التالية)
        public virtual ICollection<GraduateApplication> GraduateApplications { get; set; }
    }
}