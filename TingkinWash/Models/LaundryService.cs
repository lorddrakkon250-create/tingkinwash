using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TingkinWash.Models
{
    public class LaundryService
    {
        [Key]
        public int ServiceId { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Service Name")]
        public string ServiceName { get; set; } = "";

        [Required]
        [StringLength(500)]
        public string Description { get; set; } = "";

        [Required]
        [Range(0.01, 100000)]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Price Per Kilogram")]
        public decimal PricePerKg { get; set; }

        [Display(Name = "Available")]
        public bool IsAvailable { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}