using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("QuestionTypes")]
    public class QuestionType
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Name { get; set; } // "اختيار من متعدد", "صواب وخطأ", "مقالي"
    }
}