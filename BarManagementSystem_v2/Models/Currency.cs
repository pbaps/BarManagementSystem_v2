using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Models
{
    public class Currency
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string Name { get; set; }

        [Required, StringLength(10)]
        public string Symbol { get; set; }

        public bool IsLocal { get; set; }
    }
}