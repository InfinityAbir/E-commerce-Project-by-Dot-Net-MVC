using Ecommerce.Helpers; // For session extension
using Ecommerce.Models;
using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Controllers
{
    public class OrderController : Controller
    {
        private readonly EcommerceDbContext _context;
        private readonly ICurrentUserService _currentUser;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<OrderController> _logger;

        public OrderController(EcommerceDbContext context, ICurrentUserService currentUser, IEmailSender emailSender, ILogger<OrderController> logger)
        {
            _context = context;
            _currentUser = currentUser;
            _emailSender = emailSender;
            _logger = logger;
        }

        // An order belongs to the current session if either a logged-in
        // user's email matches, or the guest-checkout email in session matches.
        private bool OwnsOrder(Order order)
        {
            var sessionEmail = HttpContext.Session.GetString("UserEmail")
                                ?? HttpContext.Session.GetString("CustomerEmail");
            return sessionEmail != null && order.CustomerEmail == sessionEmail;
        }

        // Auto-assigns the delivery man with the fewest currently-active
        // deliveries (Processing/Shipped/OutForDelivery), so an admin
        // doesn't have to manually pick one for every order. Returns null
        // if no delivery-man accounts exist yet - Admin can still assign
        // one later via Edit.
        private async Task<int?> PickDeliveryManRoundRobinAsync()
        {
            var activeStatuses = new[] { "Processing", "Shipped", "OutForDelivery" };

            var deliveryManIds = await _context.Users
                .AsNoTracking()
                .Where(u => u.Role == Role.DeliveryMan)
                .Select(u => u.Id)
                .ToListAsync();

            if (!deliveryManIds.Any()) return null;

            var loadByDeliveryMan = await _context.Orders
                .AsNoTracking()
                .Where(o => o.AssignedDeliveryManId != null && activeStatuses.Contains(o.Status))
                .GroupBy(o => o.AssignedDeliveryManId!.Value)
                .Select(g => new { DeliveryManId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.DeliveryManId, x => x.Count);

            return deliveryManIds
                .OrderBy(id => loadByDeliveryMan.TryGetValue(id, out var count) ? count : 0)
                .ThenBy(id => id)
                .First();
        }

        // ===============================
        // Customer Checkout & Place Order
        // ===============================
        public async Task<IActionResult> Checkout()
        {
            if (!_currentUser.IsLoggedIn())
                return RedirectToAction("Login", "Account");

            var cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>("CartSession") ?? new List<CartItem>();
            if (!cart.Any())
                return RedirectToAction("Index", "Products");

            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId != null)
            {
                var customer = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value);
                if (customer != null)
                {
                    ViewBag.CustomerName = customer.Name;
                    ViewBag.CustomerEmail = customer.Email;
                    ViewBag.CustomerPhone = customer.Phone;
                    ViewBag.CustomerAddress = customer.Address;
                }
            }
            else
            {
                string? email = HttpContext.Session.GetString("CustomerEmail");
                if (!string.IsNullOrEmpty(email))
                {
                    var lastOrder = await _context.Orders
                        .AsNoTracking()
                        .Where(o => o.CustomerEmail == email)
                        .OrderByDescending(o => o.OrderDate)
                        .FirstOrDefaultAsync();

                    if (lastOrder != null)
                    {
                        ViewBag.CustomerName = lastOrder.CustomerName;
                        ViewBag.CustomerEmail = lastOrder.CustomerEmail;
                        ViewBag.CustomerPhone = lastOrder.CustomerPhone;
                        ViewBag.CustomerAddress = lastOrder.CustomerAddress;
                    }
                }
            }

            // ✅ Match CartItem.ProductId with Product.Id
            var productIds = cart.Select(c => c.ProductId).ToList();
            var products = await _context.Products
                .AsNoTracking()
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p);

            ViewBag.Products = products;
            ViewBag.Cart = cart;
            ViewBag.InsideDhakaCharge = DeliveryPricing.InsideDhakaCharge;
            ViewBag.OutsideDhakaCharge = DeliveryPricing.OutsideDhakaCharge;

            return View(cart);
        }



        // ===============================
        // Place Order
        // ===============================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(string name, string email, string phone, string address, string deliveryLocation)
        {
            if (!_currentUser.IsLoggedIn())
                return RedirectToAction("Login", "Account");

            var cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>("CartSession");
            if (cart == null || !cart.Any())
                return RedirectToAction("Index", "Products");

            // Trust the customer's own delivery-zone selection rather than
            // guessing from the address text: a substring check for
            // "Dhaka" false-negatives on well-known Dhaka localities
            // (Uttara, Mirpur, Gulshan, etc.) whenever the customer didn't
            // also type the word "Dhaka" itself, blocking valid orders.
            if (deliveryLocation != DeliveryPricing.InsideDhaka && deliveryLocation != DeliveryPricing.OutsideDhaka)
            {
                ViewBag.ErrorMessage = "❌ Please select a delivery location.";
                ViewBag.CustomerName = name;
                ViewBag.CustomerEmail = email;
                ViewBag.CustomerPhone = phone;
                ViewBag.CustomerAddress = address;
                ViewBag.SelectedDeliveryLocation = deliveryLocation;
                ViewBag.Cart = cart;

                var invalidProductIds = cart.Select(c => c.ProductId).ToList();
                ViewBag.Products = await _context.Products
                    .AsNoTracking()
                    .Where(p => invalidProductIds.Contains(p.Id))
                    .ToDictionaryAsync(p => p.Id, p => p);

                return View("Checkout", cart);
            }

            // Batch-fetch every product in the cart up front (avoids one
            // query per line item) and re-validate stock before committing -
            // this also guards against overselling under concurrent checkouts.
            var productIds = cart.Select(c => c.ProductId).ToList();
            var products = await _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p);

            foreach (var item in cart)
            {
                if (!products.TryGetValue(item.ProductId, out var product) || product.Quantity < item.Quantity)
                {
                    ViewBag.ErrorMessage = $"❌ \"{item.ProductName}\" no longer has enough stock. Please update your cart.";
                    ViewBag.CustomerName = name;
                    ViewBag.CustomerEmail = email;
                    ViewBag.CustomerPhone = phone;
                    ViewBag.CustomerAddress = address;
                    ViewBag.SelectedDeliveryLocation = deliveryLocation;
                    ViewBag.Cart = cart;
                    ViewBag.Products = products;
                    return View("Checkout", cart);
                }
            }

            decimal subtotal = cart.Sum(c => c.Price * c.Quantity);
            decimal deliveryCharge = DeliveryPricing.ChargeFor(deliveryLocation);
            decimal totalAmount = subtotal + deliveryCharge;

            var order = new Order
            {
                CustomerName = name,
                CustomerEmail = email,
                CustomerPhone = phone,
                CustomerAddress = address,
                DeliveryCharge = deliveryCharge,
                TotalAmount = totalAmount,
                PaymentMethod = "Cash on Delivery",
                Status = "Pending",
                OrderDate = DateTime.Now,
                AssignedDeliveryManId = await PickDeliveryManRoundRobinAsync()
                // TrackingNumber: keep the model's random-GUID default -
                // do NOT overwrite with a timestamp, which is guessable.
            };

            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                foreach (var item in cart)
                {
                    _context.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.OrderId,
                        ProductId = item.ProductId,
                        ProductName = item.ProductName,
                        Price = item.Price,
                        Quantity = item.Quantity
                    });

                    products[item.ProductId].Quantity -= item.Quantity;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }

            if (!HttpContext.Session.Keys.Contains("UserEmail"))
                HttpContext.Session.SetString("CustomerEmail", email);

            HttpContext.Session.Remove("CartSession");

            try
            {
                var trackingUrl = Url.Action("OrderConfirmation", "Order", new { id = order.OrderId }, Request.Scheme);
                var (subject, body) = EmailTemplates.OrderPlaced(order, cart, trackingUrl);
                await _emailSender.SendEmailAsync(order.CustomerEmail, subject, body);
            }
            catch (Exception ex)
            {
                // Don't fail order placement just because the confirmation
                // email couldn't be sent (e.g. SMTP not yet configured).
                _logger.LogError(ex, "Failed to send order-confirmation email for order {OrderId}", order.OrderId);
            }

            TempData["Success"] = "✅ Your order has been placed successfully!";
            return RedirectToAction("OrderConfirmation", new { id = order.OrderId });
        }




        // ===============================
        // Order Confirmation / My Orders
        // ===============================
        public async Task<IActionResult> OrderConfirmation(int id)
        {
            var order = await _context.Orders
                                .AsNoTracking()
                                .Include(o => o.OrderItems)
                                .ThenInclude(oi => oi.Product)
                                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null) return NotFound();

            if (!OwnsOrder(order) && !await _currentUser.IsAdminAsync())
                return StatusCode(403); // no auth scheme is registered in this app (session-based, not Identity), so Forbid() would throw

            return View(order);
        }


        public async Task<IActionResult> MyOrders()
        {
            if (!_currentUser.IsLoggedIn())
                return RedirectToAction("Login", "Account");

            string? email = HttpContext.Session.GetString("UserEmail") ?? HttpContext.Session.GetString("CustomerEmail");
            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "No orders found. Please place an order first.";
                return RedirectToAction("Index", "Products");
            }

            var orders = await _context.Orders
                                 .AsNoTracking()
                                 .Include(o => o.OrderItems)
                                 .Where(o => o.CustomerEmail == email)
                                 .OrderByDescending(o => o.OrderDate)
                                 .ToListAsync();

            return View(orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderId == id);
            if (order == null) return NotFound();

            if (!OwnsOrder(order) && !await _currentUser.IsAdminAsync())
                return StatusCode(403); // no auth scheme is registered in this app (session-based, not Identity), so Forbid() would throw

            if (order.Status == "Pending" || order.Status == "Processing")
            {
                order.Status = "Cancelled";
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("MyOrders");
        }

        // ===============================
        // Admin: Manage Orders
        // ===============================
        public async Task<IActionResult> Manage(int page = 1, int pageSize = 20)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            var ordersQuery = _context.Orders
                                 .AsNoTracking()
                                 .Include(o => o.OrderItems)
                                 .ThenInclude(oi => oi.Product)
                                 .Include(o => o.AssignedDeliveryMan)
                                 .OrderByDescending(o => o.OrderDate);

            int totalItems = await ordersQuery.CountAsync();
            var orders = await ordersQuery.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            return View(orders);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            var order = await _context.Orders
                                .Include(o => o.OrderItems)
                                .FirstOrDefaultAsync(o => o.OrderId == id);
            if (order == null) return NotFound();

            ViewBag.DeliveryMen = await _context.Users
                .AsNoTracking()
                .Where(u => u.Role == Role.DeliveryMan)
                .OrderBy(u => u.Name)
                .ToListAsync();

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("OrderId,Status,CustomerName,CustomerEmail,CustomerPhone,CustomerAddress,AssignedDeliveryManId,PaymentStatus")] Order model)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            if (id != model.OrderId) return BadRequest();

            if (ModelState.IsValid)
            {
                var order = await _context.Orders.FindAsync(id);
                if (order == null) return NotFound();

                order.Status = model.Status;
                order.CustomerName = model.CustomerName;
                order.CustomerEmail = model.CustomerEmail;
                order.CustomerPhone = model.CustomerPhone;
                order.CustomerAddress = model.CustomerAddress;
                order.AssignedDeliveryManId = model.AssignedDeliveryManId;
                order.PaymentStatus = model.PaymentStatus;

                await _context.SaveChangesAsync();
                TempData["Success"] = "✅ Order updated successfully!";
                return RedirectToAction("Manage");
            }

            ViewBag.DeliveryMen = await _context.Users
                .AsNoTracking()
                .Where(u => u.Role == Role.DeliveryMan)
                .OrderBy(u => u.Name)
                .ToListAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status, int page = 1)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            var validStatuses = new[] { "Pending", "Processing", "Shipped", "OutForDelivery", "Delivered", "Cancelled" };
            if (!validStatuses.Contains(status))
                return BadRequest();

            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound();

            order.Status = status;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"✅ Order #{id} status updated to {status}.";
            return RedirectToAction("Manage", new { page });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            var order = await _context.Orders
                                .Include(o => o.OrderItems)
                                .FirstOrDefaultAsync(o => o.OrderId == id);
            if (order == null) return NotFound();

            _context.OrderItems.RemoveRange(order.OrderItems);
            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();

            TempData["Success"] = "✅ Order deleted successfully!";
            return RedirectToAction("Manage");
        }

        public async Task<IActionResult> Print(int id)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            var order = await _context.Orders
                                .AsNoTracking()
                                .Include(o => o.OrderItems)
                                .FirstOrDefaultAsync(o => o.OrderId == id);
            if (order == null) return NotFound();

            return View(order);
        }

        // ===============================
        // Feedback Functionality
        // ===============================
        [HttpGet]
        public async Task<IActionResult> Feedback(int orderId)
        {
            var order = await _context.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order == null) return NotFound();

            // Ensure feedback only from the customer
            if (!OwnsOrder(order))
                return Unauthorized();

            return View(new Feedback
            {
                OrderId = orderId,
                CustomerName = order.CustomerName,
                CustomerEmail = order.CustomerEmail
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Feedback(Feedback model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var order = await _context.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.OrderId == model.OrderId);
            if (order == null) return NotFound();

            // Don't trust the posted name/email/order ownership - re-derive
            // from the session, same rule the GET action already enforces.
            if (!OwnsOrder(order))
                return Unauthorized();

            model.CustomerName = order.CustomerName;
            model.CustomerEmail = order.CustomerEmail;
            model.CreatedAt = DateTime.Now;

            _context.Feedbacks.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = "✅ Thank you for your feedback!";
            return RedirectToAction("OrderConfirmation", new { id = model.OrderId });
        }
    }
}
