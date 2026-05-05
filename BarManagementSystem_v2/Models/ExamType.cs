using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace BarManagementSystem_v2.Models
{
    public class ExamType
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } // مثال: "امتحان قبول", "امتحان إنهاء تدريب"
    }
}