using System;
using System.Linq;
using System.Threading.Tasks;
using Ecommerce.Models;
using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Controllers
{
    public class AdminController : Controller
    {
        private readonly EcommerceDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public AdminController(EcommerceDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<IActionResult> Dashboard()
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            // 📊 Orders summary
            var totalOrders = await _context.Orders.CountAsync();
            var totalRevenue = await _context.Orders.SumAsync(o => o.TotalAmount);
            var totalCustomers = await _context.Users.CountAsync(u => u.Role == Role.Customer);

            // 📦 Low stock & out of stock - count via SQL aggregate, only
            // materialize the capped list actually shown on the dashboard
            var lowStockCount = await _context.Products.CountAsync(p => p.Quantity < 5);
            var lowStockProducts = await _context.Products
                .AsNoTracking()
                .Where(p => p.Quantity < 5)
                .OrderBy(p => p.Quantity)
                .Take(10)
                .ToListAsync();
            var outOfStockCount = await _context.Products.CountAsync(p => p.Quantity == 0);

            // 🕒 Recent orders
            var recentOrders = await _context.Orders
                .AsNoTracking()
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToListAsync();

            // ✅ Dynamic order status counts
            var orderStatuses = await _context.Orders
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            // 💰 Monthly revenue for delivered orders
            var monthlySales = await _context.Orders
                .Where(o => o.Status == "Delivered")
                .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => x.TotalAmount) })
                .OrderBy(x => x.Year).ThenBy(x => x.Month)
                .ToListAsync();

            // 🏆 Top Selling Products (top 5 by quantity) - group by ProductId,
            // not the denormalized ProductName string, so two different
            // products that happen to share a name never get merged
            var topProducts = await _context.OrderItems
                .GroupBy(oi => oi.ProductId)
                .Select(g => new { ProductId = g.Key, TotalQty = g.Sum(x => x.Quantity) })
                .OrderByDescending(x => x.TotalQty)
                .Take(5)
                .Join(_context.Products, t => t.ProductId, p => p.Id, (t, p) => new { p.Name, t.TotalQty })
                .ToListAsync();

            // ✅ Send data to view
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalCustomers = totalCustomers;
            ViewBag.LowStockCount = lowStockCount;
            ViewBag.LowStockProducts = lowStockProducts;
            ViewBag.OutOfStockCount = outOfStockCount;
            ViewBag.RecentOrders = recentOrders;
            ViewBag.TotalOrders = totalOrders;

            // Dynamic order status cards
            ViewBag.OrderStatuses = orderStatuses.Select(s => s.Status).ToList();
            ViewBag.OrderStatusCounts = orderStatuses.Select(s => s.Count).ToList();

            // Monthly revenue chart
            ViewBag.MonthLabels = monthlySales.Select(m => $"{m.Month}/{m.Year}").ToList();
            ViewBag.MonthSales = monthlySales.Select(m => m.Total).ToList();

            // Top products chart
            ViewBag.TopProductNames = topProducts.Select(p => p.Name).ToList();
            ViewBag.TopProductQty = topProducts.Select(p => p.TotalQty).ToList();

            return View(); // Views/Admin/Dashboard.cshtml
        }

        // ===============================
        // Show All Feedback
        // ===============================
        public async Task<IActionResult> Feedbacks(int page = 1, int pageSize = 20)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            var feedbacksQuery = _context.Feedbacks
                                    .AsNoTracking()
                                    .Include(f => f.Order) // so admin can see which order
                                    .OrderByDescending(f => f.CreatedAt);

            int totalItems = await feedbacksQuery.CountAsync();
            var feedbacks = await feedbacksQuery.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            return View(feedbacks);
        }

        // ===============================
        // Delete Feedback
        // ===============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFeedback(int id)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            var feedback = await _context.Feedbacks.FindAsync(id);
            if (feedback == null) return NotFound();

            _context.Feedbacks.Remove(feedback);
            await _context.SaveChangesAsync();

            TempData["Success"] = "✅ Feedback deleted successfully!";
            return RedirectToAction("Feedbacks");
        }
    }
}
