using Ecommerce.Models;
using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Controllers
{
    public class OrderTrackingController : Controller
    {
        private readonly EcommerceDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public OrderTrackingController(EcommerceDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        // Show search form
        [HttpGet]
        public IActionResult Track()
        {
            if (!_currentUser.IsLoggedIn())
                return RedirectToAction("Login", "Account");

            return View();
        }

        // Handle search
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Track(string trackingNumber)
        {
            if (!_currentUser.IsLoggedIn())
                return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(trackingNumber))
            {
                ViewBag.Message = "Please enter a tracking number.";
                return View();
            }

            var order = await _context.Orders
                                .AsNoTracking()
                                .Include(o => o.OrderItems)
                                    .ThenInclude(oi => oi.Product) // ✅ Load Product for each item
                                .FirstOrDefaultAsync(o => o.TrackingNumber == trackingNumber);

            if (order == null)
            {
                ViewBag.Message = "No order found with this tracking number.";
                return View();
            }

            var sessionEmail = HttpContext.Session.GetString("UserEmail")
                                ?? HttpContext.Session.GetString("CustomerEmail");
            bool owns = sessionEmail != null && order.CustomerEmail == sessionEmail;

            if (!owns && !await _currentUser.IsAdminAsync())
            {
                ViewBag.Message = "No order found with this tracking number.";
                return View();
            }

            return View("TrackResult", order);
        }
    }
}
