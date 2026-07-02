using managementSystem.Data;
using managementSystem.Models;
using managementSystem.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace managementSystem.Controllers
{
    public class SalesController : Controller
    {
        private readonly ISalesService _salesService;
        private readonly ApplicationDbContext _context; 

        public SalesController(ISalesService salesService, ApplicationDbContext context)
        {
            _salesService = salesService;
            _context = context;
        }

        // SELL PAGE
        public IActionResult Sell()
        {
            ViewBag.Products = _context.Products.ToList();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Sell(int productId, int quantity)
        {
            try
            {
                // resolve cashier id from current user
                var cashierId = User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? User?.Identity?.Name ?? "SYSTEM";
                await _salesService.ProcessSaleAsync(productId, quantity, cashierId);
                return RedirectToAction("Sell");
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "An unexpected error occurred while processing the sale.");
            }

            ViewBag.Products = _context.Products.ToList();
            return View();
        }
    }
}