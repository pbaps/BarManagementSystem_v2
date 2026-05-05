using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("CouncilSessions")]
    public class CouncilSession
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "رقم الجلسة")]
        public int SessionNumber { get; set; }

        [Display(Name = "العام")]
        public int Year { get; set; }

        [Display(Name = "تاريخ الانعقاد")]
        public DateTime SessionDate { get; set; }

        [Display(Name = "مكان الانعقاد")]
        public string Location { get; set; }

        [Display(Name = "ملف المحضر الموقع")]
        public string SignedMinutesPath { get; set; }

        [Display(Name = "تم الإغلاق")]
        public bool IsFinalized { get; set; }

        public virtual ICollection<SessionAttendance> Attendees { get; set; }
        public virtual ICollection<AgendaItem> AgendaItems { get; set; }
    }
}