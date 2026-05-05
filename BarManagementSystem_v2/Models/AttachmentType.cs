using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace BarManagementSystem_v2.Models
{
    public class AttachmentType
    {
        [Key]
        public int Id { get; set; }
        [Required, StringLength(100)]
        public string Name { get; set; } // مثال: صورة هوية، حسن سير وسلوك، إفادة عدم وظيفة
        // 💡   هل المرفق إجباري لطلاب التدريب الجدد؟

        public bool IsRequired { get; set; }
    }
}