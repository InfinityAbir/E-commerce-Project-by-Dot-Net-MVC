using Ecommerce.Helpers;
using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Controllers
{
    // The delivery man's own restricted view - only ever sees/acts on
    // orders assigned to them, never the full order list.
    public class DeliveryController : Controller
    {
        private readonly EcommerceDbContext _context;
        private readonly ICurrentUserService _currentUser;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<DeliveryController> _logger;

        public DeliveryController(EcommerceDbContext context, ICurrentUserService currentUser, IEmailSender emailSender, ILogger<DeliveryController> logger)
        {
            _context = context;
            _currentUser = currentUser;
            _emailSender = emailSender;
            _logger = logger;
        }

        public async Task<IActionResult> Dashboard()
        {
            if (!await _currentUser.IsDeliveryManAsync())
                return RedirectToAction("Login", "Account");

            var user = await _currentUser.GetCurrentUserAsync();

            var orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                .Where(o => o.AssignedDeliveryManId == user!.Id && o.Status != "Cancelled")
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkDelivered(int id)
        {
            if (!await _currentUser.IsDeliveryManAsync())
                return RedirectToAction("Login", "Account");

            var user = await _currentUser.GetCurrentUserAsync();
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderId == id);
            if (order == null) return NotFound();

            if (order.AssignedDeliveryManId != user!.Id)
                return StatusCode(403); // no auth scheme is registered in this app (session-based, not Identity), so Forbid() would throw

            if (order.Status == "Shipped" || order.Status == "OutForDelivery")
            {
                order.Status = "Delivered";
                await _context.SaveChangesAsync();
                TempData["Success"] = "✅ Order marked as delivered.";

                try
                {
                    var feedbackUrl = Url.Action("MyOrders", "Order", null, Request.Scheme);
                    var (subject, body) = EmailTemplates.OrderDelivered(order, feedbackUrl);
                    await _emailSender.SendEmailAsync(order.CustomerEmail, subject, body);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send delivery-completed email for order {OrderId}", order.OrderId);
                }
            }

            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(int id)
        {
            if (!await _currentUser.IsDeliveryManAsync())
                return RedirectToAction("Login", "Account");

            var user = await _currentUser.GetCurrentUserAsync();
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderId == id);
            if (order == null) return NotFound();

            if (order.AssignedDeliveryManId != user!.Id)
                return StatusCode(403); // no auth scheme is registered in this app (session-based, not Identity), so Forbid() would throw

            // Payment can only be confirmed once the order has actually
            // been handed over - cash-on-delivery is collected at drop-off.
            if (order.Status == "Delivered" && order.PaymentStatus != "Paid")
            {
                order.PaymentStatus = "Paid";
                order.PaymentConfirmedAt = DateTime.Now;
                await _context.SaveChangesAsync();
                TempData["Success"] = "✅ Payment confirmed.";

                try
                {
                    var (subject, body) = EmailTemplates.PaymentConfirmed(order);
                    await _emailSender.SendEmailAsync(order.CustomerEmail, subject, body);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send payment-confirmed email for order {OrderId}", order.OrderId);
                }
            }

            return RedirectToAction(nameof(Dashboard));
        }
    }
}
