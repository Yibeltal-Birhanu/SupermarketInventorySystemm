using managementSystem.Data;
using System;
using System.Linq;
using System.Threading.Tasks;
using managementSystem.Data;
using managementSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace managementSystem.Services
{
    public class SalesService : ISalesService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<SalesService> _logger;

        public SalesService(ApplicationDbContext context, ILogger<SalesService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task ProcessSaleAsync(SaleRequest request, string cashierId)
        {
            if (request == null || request.Items == null || !request.Items.Any())
                throw new ArgumentException("Sale request must contain at least one item.", nameof(request));

            var strategy = _context.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();

                // load products involved
                var productIds = request.Items.Select(i => i.ProductId).ToList();
                var products = await _context.Products
                    .Where(p => productIds.Contains(p.ProductId))
                    .ToDictionaryAsync(p => p.ProductId);

                // validate
                foreach (var item in request.Items)
                {
                    if (!products.TryGetValue(item.ProductId, out var prod))
                        throw new BusinessException($"Product {item.ProductId} not found.");

                    if (prod.Stock < item.Quantity)
                        throw new BusinessException($"Not enough stock for {prod.Name}.");
                }

                // reduce stock
                foreach (var item in request.Items)
                {
                    var prod = products[item.ProductId];
                    prod.Stock -= item.Quantity;
                }

                // create sale with multiple items
                var sale = new Sale
                {
                    InvoiceNumber = Guid.NewGuid().ToString().Substring(0, 8),
                    CashierId = cashierId,
                    SaleDate = DateTime.Now,
                    TotalAmount = 0m
                };

                foreach (var item in request.Items)
                {
                    var prod = products[item.ProductId];
                    var lineTotal = prod.Price * item.Quantity;
                    sale.TotalAmount += lineTotal;

                    sale.SaleItems.Add(new SaleItem
                    {
                        ProductId = prod.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = prod.Price,
                        LineTotal = lineTotal
                    });
                }

                _context.Sales.Add(sale);

                try
                {
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    _logger.LogWarning(ex, "Concurrency conflict while processing multi-item sale");
                    throw new BusinessException("A concurrency conflict occurred. Please retry the operation.");
                }
            });
        }

        public async Task ProcessSaleAsync(int productId, int quantity, string cashierId)
        {
            if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));

            // Use EF Core execution strategy to handle transient failures
            var strategy = _context.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                // Use a transaction to ensure atomicity
                await using var transaction = await _context.Database.BeginTransactionAsync();

                var product = await _context.Products
                    .Where(p => p.ProductId == productId)
                    .FirstOrDefaultAsync();

                if (product == null) throw new BusinessException("Product not found.");

                if (product.Stock < quantity) throw new BusinessException($"Not enough stock for {product.Name}.");

                // Reduce stock
                product.Stock -= quantity;

                // Create sale and sale item
                var sale = new Sale
                {
                    InvoiceNumber = Guid.NewGuid().ToString().Substring(0, 8),
                    CashierId = cashierId,
                    SaleDate = DateTime.Now,
                    TotalAmount = product.Price * quantity
                };

                var saleItem = new SaleItem
                {
                    ProductId = productId,
                    Quantity = quantity,
                    UnitPrice = product.Price,
                    LineTotal = product.Price * quantity
                };

                sale.SaleItems.Add(saleItem);

                _context.Sales.Add(sale);

                try
                {
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    _logger.LogWarning(ex, "Concurrency conflict while processing sale for product {ProductId}", productId);
                    throw new BusinessException("The product was updated by another user. Please retry the operation.");
                }
            });
        }
    }
}
