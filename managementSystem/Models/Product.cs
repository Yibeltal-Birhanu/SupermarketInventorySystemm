using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace managementSystem.Models
{
    public class Product
    {
        [Key]
        public int ProductId { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public decimal Price { get; set; }

        [Required]
        public int Stock { get; set; }

        public DateTime ExpireDate { get; set; }

        // ONLY ONE FK (IMPORTANT)
        public int CategoryId { get; set; }

        public Category? Category { get; set; }

        // Concurrency token to protect stock updates
        [Timestamp]
        public byte[]? RowVersion { get; set; }
    }
}