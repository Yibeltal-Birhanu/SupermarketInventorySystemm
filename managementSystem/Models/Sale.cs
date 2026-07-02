using managementSystem.Data;
using System.ComponentModel.DataAnnotations;

namespace managementSystem.Models
{
    public class Sale
    {
        [Key]
        public int SaleId { get; set; }

        public string InvoiceNumber { get; set; } = string.Empty;

        public string CashierId { get; set; } = string.Empty;

        public ApplicationUser? Cashier { get; set; }

        public DateTime SaleDate { get; set; } = DateTime.Now;

        public decimal TotalAmount { get; set; }

        // Navigation Property
        public ICollection<SaleItem> SaleItems { get; set; }
            = new List<SaleItem>();
    }
}