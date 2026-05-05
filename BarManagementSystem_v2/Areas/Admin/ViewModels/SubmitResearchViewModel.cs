using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class SubmitResearchViewModel
    {
        [Required]
        public int GraduateApplicationId { get; set; }

        [Display(Name = "اسم المتدرب")]
        public string TraineeName { get; set; }

        [Required(ErrorMessage = "عنوان البحث مطلوب")]
        [StringLength(500, ErrorMessage = "العنوان طويل جدًا")]
        [Display(Name = "عنوان البحث القانوني")]
        public string Title { get; set; }

        [Required(ErrorMessage = "تاريخ التقديم مطلوب")]
        [Display(Name = "تاريخ تقديم البحث")]
        [DataType(DataType.Date)]
        public DateTime SubmissionDate { get; set; } = DateTime.Now;
    }
}