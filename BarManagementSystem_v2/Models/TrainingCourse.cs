using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace BarManagementSystem_v2.Models
{
    public class TrainingCourse
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم الدورة مطلوب")]
        [Display(Name = "اسم الدورة")]
        [StringLength(200)]
        public string CourseName { get; set; }

        [Display(Name = "وصف الدورة")]
        public string Description { get; set; }

        public virtual ICollection<TrainingSession> Sessions { get; set; }
    }
}