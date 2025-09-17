using System.Linq;
using Ecommerce.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Controllers
{
    public class AdminController : Controller
    {
        private readonly EcommerceDbContext _context;

        public AdminController(EcommerceDbContext context)
        {
            _context = context;
        }
        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("UserRole");
            return role != null && role == "Admin";
        }

        public IActionResult Dashboard()
        {
            // ✅ Ensure only Admin can access
            int? userId = HttpContext.Session.GetInt32("UserId");
            string? role = HttpContext.Session.GetString("UserRole");

            if (userId == null || role != "Admin")
                return RedirectToAction("Login", "Account");

            // 📊 Orders summary
            var totalOrders = _context.Orders.Count();
            var totalRevenue = _context.Orders.Sum(o => o.TotalAmount);
            // Count all registered users who are customers
            var totalCustomers = _context.Users.Count(u => u.Role == Role.Customer);

            // 📦 Low stock & out of stock
            var lowStockProducts = _context.Products.Where(p => p.Quantity < 5).ToList();
            var outOfStockCount = _context.Products.Count(p => p.Quantity == 0);

            // 🕒 Recent orders
            var recentOrders = _context.Orders.OrderByDescending(o => o.OrderDate).Take(5).ToList();

            // ✅ Dynamic order status counts
            var orderStatuses = _context.Orders
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToList();

            // 💰 Monthly revenue for delivered orders
            var monthlySales = _context.Orders
                .Where(o => o.Status == "Delivered")
                .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => x.TotalAmount) })
                .OrderBy(x => x.Year).ThenBy(x => x.Month)
                .ToList();

            // 🏆 Top Selling Products (top 5 by quantity)
            var topProducts = _context.OrderItems
                .GroupBy(oi => oi.ProductName)
                .Select(g => new { ProductName = g.Key, TotalQty = g.Sum(x => x.Quantity) })
                .OrderByDescending(x => x.TotalQty)
                .Take(5)
                .ToList();

            // ✅ Send data to view
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalCustomers = totalCustomers;
            ViewBag.LowStockCount = lowStockProducts.Count;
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
            ViewBag.TopProductNames = topProducts.Select(p => p.ProductName).ToList();
            ViewBag.TopProductQty = topProducts.Select(p => p.TotalQty).ToList();

            return View(); // Views/Admin/Dashboard.cshtml

        }
        // ===============================
        // Show All Feedback
        // ===============================
        public IActionResult Feedbacks()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var feedbacks = _context.Feedbacks
                                    .Include(f => f.Order) // so admin can see which order
                                    .OrderByDescending(f => f.CreatedAt)
                                    .ToList();

            return View(feedbacks);
        }

        // ===============================
        // Delete Feedback
        // ===============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteFeedback(int id)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var feedback = _context.Feedbacks.Find(id);
            if (feedback == null) return NotFound();

            _context.Feedbacks.Remove(feedback);
            _context.SaveChanges();

            TempData["Success"] = "✅ Feedback deleted successfully!";
            return RedirectToAction("Feedbacks");
        }
    }
}
