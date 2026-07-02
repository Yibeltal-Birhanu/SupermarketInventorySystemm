using System;
using System.Collections.Generic;

namespace managementSystem.Models.ViewModels
{
    public class ReportProductViewModel
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Stock { get; set; }
        public decimal Price { get; set; }
        public int QuantitySold { get; set; }
        public decimal Revenue { get; set; }
        // Stock value = Price * Stock
        public decimal StockValue => Price * Stock;
    }

    public class InventoryReportViewModel
    {
        public DateTime Date { get; set; }
        public int TotalProducts { get; set; }
        public int TotalCategories { get; set; }
        public decimal TotalStockValue { get; set; }
        public int LowStockCount { get; set; }
        public int OutOfStockCount { get; set; }
        public int ExpiredCount { get; set; }

        public int SalesCount { get; set; }
        public decimal SalesRevenue { get; set; }

        public List<ReportProductViewModel> TopProducts { get; set; } = new();
        public List<ReportProductViewModel> AllProducts { get; set; } = new();
    }
}
