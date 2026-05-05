using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    public class Attachment
    {
        [Key]
        public int Id { get; set; }

        public int GraduateApplicationId { get; set; }
        [ForeignKey("GraduateApplicationId")]
        public virtual GraduateApplication GraduateApplication { get; set; }

        public int AttachmentTypeId { get; set; }
        [ForeignKey("AttachmentTypeId")]
        public virtual AttachmentType AttachmentType { get; set; }

        [Required]
        public string FilePath { get; set; } // مسار الملف على السيرفر

        [Required]
        public string OriginalFileName { get; set; }

        public DateTime UploadDate { get; set; } = DateTime.Now;
    }
}