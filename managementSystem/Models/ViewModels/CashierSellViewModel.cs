using managementSystem.Models;

namespace managementSystem.Models.ViewModels
{
    public class CashierSellViewModel
    {
        public List<Product> Products { get; set; } = new();
        public List<CartItemViewModel> Cart { get; set; } = new();
        public decimal TotalAmount { get; set; }
    }

    public class CartItemViewModel
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public decimal Price { get; set; }

        public decimal Total => Quantity * Price;
    }
}