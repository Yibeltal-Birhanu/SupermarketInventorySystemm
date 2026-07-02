using managementSystem.Data;
using managementSystem.Models;
using managementSystem.Models.ViewModels;
using managementSystem.Services;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace managementSystem.Controllers
{
    [Authorize]
    public class CashierController : Controller
    {
        private const string SessionCartKey = "Cart";

        private readonly ApplicationDbContext _context;
        private readonly ISalesService _salesService;

        public CashierController(ApplicationDbContext context, ISalesService salesService)
        {
            _context = context;
            _salesService = salesService;
        }

        // PAGE
        public IActionResult Sell()
        {
            var model = new CashierSellViewModel
            {
                Products = _context.Products.ToList()
            };

            // load cart from session
            var cartJson = HttpContext.Session.GetString(SessionCartKey);
            if (!string.IsNullOrEmpty(cartJson))
            {
                try
                {
                    model.Cart = JsonSerializer.Deserialize<List<CartItemViewModel>>(cartJson) ?? new();
                    model.TotalAmount = model.Cart.Sum(c => c.Total);
                }
                catch
                {
                    model.Cart = new();
                    model.TotalAmount = 0;
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddToCart(int productId, int quantity = 1)
        {
            var product = _context.Products.Find(productId);
            if (product == null)
            {
                return NotFound();
            }

            var cart = GetCartFromSession();

            var existing = cart.FirstOrDefault(c => c.ProductId == productId);
            if (existing != null)
            {
                existing.Quantity += quantity;
            }
            else
            {
                cart.Add(new CartItemViewModel
                {
                    ProductId = product.ProductId,
                    ProductName = product.Name,
                    Quantity = quantity,
                    Price = product.Price
                });
            }

            SaveCartToSession(cart);

            return RedirectToAction("Sell");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveFromCart(int productId)
        {
            var cart = GetCartFromSession();
            cart.RemoveAll(c => c.ProductId == productId);
            SaveCartToSession(cart);
            return RedirectToAction("Sell");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateCart(int productId, int quantity)
        {
            var cart = GetCartFromSession();
            var item = cart.FirstOrDefault(c => c.ProductId == productId);
            if (item != null)
            {
                if (quantity <= 0) cart.Remove(item);
                else item.Quantity = quantity;
            }

            SaveCartToSession(cart);
            return RedirectToAction("Sell");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCartFromSession();
            if (cart == null || cart.Count == 0)
            {
                ModelState.AddModelError("", "Cart is empty.");
                return RedirectToAction("Sell");
            }

            var request = new SaleRequest
            {
                Items = cart.Select(c => new SaleRequestItem { ProductId = c.ProductId, Quantity = c.Quantity }).ToList()
            };

            try
            {
                // use logged-in user id as cashier id
                var cashierId = User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? User?.Identity?.Name ?? "SYSTEM";
                await _salesService.ProcessSaleAsync(request, cashierId);

                // clear cart
                HttpContext.Session.Remove(SessionCartKey);

                TempData["SuccessMessage"] = "Sale completed successfully.";
                return RedirectToAction("Sell");
            }
            catch (BusinessException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Sell");
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "An unexpected error occurred while processing the sale.";
                return RedirectToAction("Sell");
            }
        }

        private List<CartItemViewModel> GetCartFromSession()
        {
            var cartJson = HttpContext.Session.GetString(SessionCartKey);
            if (string.IsNullOrEmpty(cartJson)) return new List<CartItemViewModel>();

            try
            {
                return JsonSerializer.Deserialize<List<CartItemViewModel>>(cartJson) ?? new List<CartItemViewModel>();
            }
            catch
            {
                return new List<CartItemViewModel>();
            }
        }

        private void SaveCartToSession(List<CartItemViewModel> cart)
        {
            var json = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString(SessionCartKey, json);
        }

        // Transactions / receipts
        public IActionResult Transactions()
        {
            var userId = User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

            IQueryable<Sale> query = _context.Sales
                .Include(s => s.SaleItems).ThenInclude(si => si.Product)
                .OrderByDescending(s => s.SaleDate);

            if (!User.IsInRole("Admin"))
            {
                query = query.Where(s => s.CashierId == userId);
            }

            var list = query.Take(200).ToList();

            return View(list);
        }

        public IActionResult Receipt(int id)
        {
            var sale = _context.Sales
                .Include(s => s.SaleItems).ThenInclude(si => si.Product)
                .FirstOrDefault(s => s.SaleId == id);

            if (sale == null) return NotFound();

            // basic permission: non-admin can only view their own receipts
            if (!User.IsInRole("Admin") && sale.CashierId != (User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty))
            {
                return Forbid();
            }

            return View(sale);
        }

        // Search products for cashier (simple name/category search)
        public IActionResult Search(string q, int? categoryId)
        {
            var products = _context.Products.Include(p => p.Category).AsQueryable();

            if (!string.IsNullOrEmpty(q))
            {
                products = products.Where(p => p.Name.Contains(q));
            }

            if (categoryId != null)
            {
                products = products.Where(p => p.CategoryId == categoryId);
            }

            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Query = q;
            ViewBag.CategoryId = categoryId;

            return View(products.ToList());
        }

        // Stock view for cashier with quick filters
        public IActionResult Stock(string filter)
        {
            var products = _context.Products.Include(p => p.Category).AsQueryable();

            switch ((filter ?? string.Empty).ToLowerInvariant())
            {
                case "low":
                    products = products.Where(p => p.Stock > 0 && p.Stock <= 5);
                    break;
                case "out":
                    products = products.Where(p => p.Stock == 0);
                    break;
                case "expired":
                    products = products.Where(p => p.ExpireDate < DateTime.Now);
                    break;
                case "expiring":
                    var limit = DateTime.Now.AddDays(7);
                    products = products.Where(p => p.ExpireDate >= DateTime.Now && p.ExpireDate <= limit);
                    break;
                default:
                    // default all products
                    break;
            }

            ViewBag.Filter = filter;

            return View(products.ToList());
        }
    }
}
