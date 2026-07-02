using System.Collections.Generic;

namespace managementSystem.Services
{
    public class SaleRequest
    {
        public List<SaleRequestItem> Items { get; set; } = new();
    }

    public class SaleRequestItem
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
}
