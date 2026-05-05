using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Models
{
    public class OathCeremony
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "عنوان الجلسة مطلوب")]
        [StringLength(150)]
        [Display(Name = "عنوان الجلسة (الدورة)")]
        public string Title { get; set; } // مثال: دورة حلف يمين فوج غزة - مايو 2026

        [Required(ErrorMessage = "تاريخ ووقت الجلسة مطلوب")]
        [Display(Name = "موعد الجلسة")]
        public DateTime CeremonyDate { get; set; }

        [Display(Name = "مكان الانعقاد")]
        [StringLength(200)]
        public string Location { get; set; }

        [Display(Name = "حالة الجلسة")]
        [StringLength(50)]
        public string Status { get; set; } = "مجدولة"; // مجدولة، مكتملة، ملغاة

        // العلاقة: الجلسة الواحدة تحتوي على عدة طلبات (محامين)
        public virtual ICollection<OathRequest> OathRequests { get; set; }
    }
}