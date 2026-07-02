using managementSystem.Data;
using managementSystem.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace managementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        // ---------- User management for Admin ----------
        [HttpGet]
        public IActionResult CreateUser()
        {
            var roles = _context.Roles.Select(r => r.Name).ToList();
            var model = new managementSystem.Models.ViewModels.AdminCreateUserViewModel
            {
                Roles = roles
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(managementSystem.Models.ViewModels.AdminCreateUserViewModel model)
        {
            if (!ModelState.IsValid) {
                model.Roles = _context.Roles.Select(r => r.Name).ToList();
                return View(model);
            }

            var user = new ApplicationUser { UserName = model.Email, Email = model.Email, EmailConfirmed = true };
            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                if (model.SelectedRoles != null && model.SelectedRoles.Count > 0)
                {
                    await _userManager.AddToRolesAsync(user, model.SelectedRoles);
                }
                return RedirectToAction(nameof(Users));
            }

            foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
            model.Roles = _context.Roles.Select(r => r.Name).ToList();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var allRoles = _context.Roles.Select(r => r.Name).ToList();
            var userRoles = (await _userManager.GetRolesAsync(user)).ToList();

            var model = new managementSystem.Models.ViewModels.AdminEditUserViewModel
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                Roles = allRoles,
                SelectedRoles = userRoles
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(managementSystem.Models.ViewModels.AdminEditUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Roles = _context.Roles.Select(r => r.Name).ToList();
                return View(model);
            }

            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null) return NotFound();

            user.Email = model.Email;
            user.UserName = model.Email;

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                foreach (var e in updateResult.Errors) ModelState.AddModelError(string.Empty, e.Description);
                model.Roles = _context.Roles.Select(r => r.Name).ToList();
                return View(model);
            }

            // update roles
            var currentRoles = await _userManager.GetRolesAsync(user);
            var rolesToAdd = model.SelectedRoles.Except(currentRoles).ToList();
            var rolesToRemove = currentRoles.Except(model.SelectedRoles).ToList();

            if (rolesToRemove.Any()) await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (rolesToAdd.Any()) await _userManager.AddToRolesAsync(user, rolesToAdd);

            // update password if provided
            if (!string.IsNullOrEmpty(model.NewPassword))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var pwResult = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
                if (!pwResult.Succeeded)
                {
                    foreach (var e in pwResult.Errors) ModelState.AddModelError(string.Empty, e.Description);
                    model.Roles = _context.Roles.Select(r => r.Name).ToList();
                    return View(model);
                }
            }

            return RedirectToAction(nameof(Users));
        }
        //private readonly UserManager<ApplicationUser> _userManager;
        //public AdminController(UserManager<ApplicationUser> userManager)
        //{
        //    _userManager = userManager;
        //}
        public async Task<IActionResult> Users()
        {
            var users = _userManager.Users.ToList();

            var userList = new List<UserWithRolesViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                userList.Add(new UserWithRolesViewModel
                {
                    Id = user.Id,
                    Email = user.Email,
                    UserName = user.UserName,
                    Roles = roles
                });
            }

            return View(userList);
        }
        public IActionResult Index()
        {
            var categoryData = _context.Categories
    .Select(c => new
    {
        Name = c.Name,
        ProductCount = _context.Products.Count(p => p.CategoryId == c.CategoryId)
    })
    .ToList();

            ViewBag.CategoryNames = categoryData.Select(x => x.Name).ToList();
            ViewBag.CategoryCounts = categoryData.Select(x => x.ProductCount).ToList();
            ViewBag.TotalUsers = _userManager.Users.Count();
            ViewBag.TotalProducts = _context.Products.Count();
            ViewBag.TotalCategories = _context.Categories.Count();

            ViewBag.LowStock = _context.Products
                .Count(p => p.Stock > 0 && p.Stock <= 5);

            ViewBag.OutOfStock = _context.Products
                .Count(p => p.Stock == 0);

            ViewBag.Expired = _context.Products
                .Count(p => p.ExpireDate < DateTime.Now);

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MakeAdmin(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user != null)
            {
                await _userManager.RemoveFromRoleAsync(user, "User");
                await _userManager.AddToRoleAsync(user, "Admin");
            }

            return RedirectToAction("Users");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MakeUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user != null)
            {
                await _userManager.RemoveFromRoleAsync(user, "Admin");
                await _userManager.AddToRoleAsync(user, "User");
            }

            return RedirectToAction("Users");
        }
        public IActionResult LowStockProducts()
        {
            var products = _context.Products
                .Include(p => p.Category)
                .Where(p => p.Stock > 0 && p.Stock <= 5)
                .ToList();

            return View(products);
        }

        // Daily inventory & sales report
        public IActionResult DailyReport(DateTime? date, bool export = false)
        {
            var reportDate = date?.Date ?? DateTime.Now.Date;

            // inventory snapshot
            var products = _context.Products.ToList();
            var categories = _context.Categories.Count();

            var totalStockValue = products.Sum(p => p.Price * p.Stock);
            var lowStock = products.Count(p => p.Stock > 0 && p.Stock <= 5);
            var outOfStock = products.Count(p => p.Stock == 0);
            var expired = products.Count(p => p.ExpireDate < DateTime.Now);

            // sales for the date
            var sales = _context.Sales
                .Where(s => s.SaleDate.Date == reportDate)
                .SelectMany(s => s.SaleItems)
                .ToList();

            var salesCount = sales.Sum(si => si.Quantity);
            var salesRevenue = sales.Sum(si => si.LineTotal);

            // top products by quantity sold
            var top = sales.GroupBy(si => si.ProductId)
                .Select(g => new { ProductId = g.Key, Qty = g.Sum(x => x.Quantity), Rev = g.Sum(x => x.LineTotal) })
                .OrderByDescending(x => x.Qty)
                .Take(10)
                .ToList();

            var topProducts = top.Join(_context.Products, t => t.ProductId, p => p.ProductId, (t, p) => new managementSystem.Models.ViewModels.ReportProductViewModel
            {
                ProductId = p.ProductId,
                Name = p.Name,
                Stock = p.Stock,
                Price = p.Price,
                QuantitySold = t.Qty,
                Revenue = t.Rev
            }).ToList();

            var allProducts = products.Select(p => new managementSystem.Models.ViewModels.ReportProductViewModel
            {
                ProductId = p.ProductId,
                Name = p.Name,
                Stock = p.Stock,
                Price = p.Price,
                QuantitySold = sales.Where(si => si.ProductId == p.ProductId).Sum(si => si.Quantity),
                Revenue = sales.Where(si => si.ProductId == p.ProductId).Sum(si => si.LineTotal)
            }).ToList();

            var model = new managementSystem.Models.ViewModels.InventoryReportViewModel
            {
                Date = reportDate,
                TotalProducts = products.Count,
                TotalCategories = categories,
                TotalStockValue = totalStockValue,
                LowStockCount = lowStock,
                OutOfStockCount = outOfStock,
                ExpiredCount = expired,
                SalesCount = salesCount,
                SalesRevenue = salesRevenue,
                TopProducts = topProducts,
                AllProducts = allProducts
            };

            if (export)
            {
                // CSV export
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("ProductId,Name,Stock,Price,QuantitySold,Revenue");
                foreach (var p in model.AllProducts)
                {
                    sb.AppendLine($"{p.ProductId},\"{p.Name}\",{p.Stock},{p.Price},{p.QuantitySold},{p.Revenue}");
                }
                var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
                return File(bytes, "text/csv", $"daily-report-{reportDate:yyyyMMdd}.csv");
            }

            return View(model);
        }

        // Weekly inventory & sales report
        public IActionResult WeeklyReport(DateTime? startDate, bool export = false)
        {
            var start = startDate?.Date ?? DateTime.Now.Date.AddDays(-6);
            var end = start.AddDays(6);

            var products = _context.Products.ToList();
            var categories = _context.Categories.Count();

            var totalStockValue = products.Sum(p => p.Price * p.Stock);

            // sales in range
            var saleItems = _context.SaleItems
                .Where(si => si.Sale.SaleDate.Date >= start && si.Sale.SaleDate.Date <= end)
                .ToList();

            var totalQty = saleItems.Sum(si => si.Quantity);
            var totalRevenue = saleItems.Sum(si => si.LineTotal);

            var top = saleItems.GroupBy(si => si.ProductId)
                .Select(g => new { ProductId = g.Key, Qty = g.Sum(x => x.Quantity), Rev = g.Sum(x => x.LineTotal) })
                .OrderByDescending(x => x.Qty)
                .Take(20)
                .ToList();

            var topProducts = top.Join(_context.Products, t => t.ProductId, p => p.ProductId, (t, p) => new managementSystem.Models.ViewModels.ReportProductViewModel
            {
                ProductId = p.ProductId,
                Name = p.Name,
                Stock = p.Stock,
                Price = p.Price,
                QuantitySold = t.Qty,
                Revenue = t.Rev
            }).ToList();

            var model = new managementSystem.Models.ViewModels.InventoryReportViewModel
            {
                Date = start,
                TotalProducts = products.Count,
                TotalCategories = categories,
                TotalStockValue = totalStockValue,
                SalesCount = totalQty,
                SalesRevenue = totalRevenue,
                TopProducts = topProducts,
                AllProducts = products.Select(p => new managementSystem.Models.ViewModels.ReportProductViewModel
                {
                    ProductId = p.ProductId,
                    Name = p.Name,
                    Stock = p.Stock,
                    Price = p.Price,
                    QuantitySold = saleItems.Where(si => si.ProductId == p.ProductId).Sum(si => si.Quantity),
                    Revenue = saleItems.Where(si => si.ProductId == p.ProductId).Sum(si => si.LineTotal)
                }).ToList()
            };

            if (export)
            {
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("ProductId,Name,Stock,Price,QuantitySold,Revenue");
                foreach (var p in model.AllProducts)
                {
                    sb.AppendLine($"{p.ProductId},\"{p.Name}\",{p.Stock},{p.Price},{p.QuantitySold},{p.Revenue}");
                }
                var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
                return File(bytes, "text/csv", $"weekly-report-{start:yyyyMMdd}-{end:yyyyMMdd}.csv");
            }

            ViewBag.WeekStart = start;
            ViewBag.WeekEnd = end;
            return View(model);
        }
        public IActionResult OutOfStock()
        {
            var products = _context.Products
                .Include(p => p.Category)
                .Where(p => p.Stock == 0)
                .ToList();

            return View(products);
        }
        public IActionResult ExpiredProducts()
        {
            var products = _context.Products
                .Include(p => p.Category)
                .Where(p => p.ExpireDate < DateTime.Now)
                .ToList();

            return View(products);
        }
        public IActionResult ExpiringSoon()
        {
            var limitDate = DateTime.Now.AddDays(7);

            var products = _context.Products
                .Include(p => p.Category)
                .Where(p => p.ExpireDate >= DateTime.Now &&
                            p.ExpireDate <= limitDate)
                .ToList();

            return View(products);
        }

    }
}
