using Ecommerce.Helpers; // For session extension
using Ecommerce.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Controllers
{
    public class OrderController : Controller
    {
        private readonly EcommerceDbContext _context;

        public OrderController(EcommerceDbContext context)
        {
            _context = context;
        }

        // Admin check
        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("UserRole");
            return role != null && role == "Admin";
        }

        private bool IsUserLoggedIn()
        {
            return HttpContext.Session.GetInt32("UserId") != null || HttpContext.Session.Keys.Contains("CustomerEmail");
        }

        // ===============================
        // Customer Checkout & Place Order
        // ===============================
        public IActionResult Checkout()
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>("CartSession") ?? new List<CartItem>();
            if (!cart.Any())
                return RedirectToAction("Index", "Products");

            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId != null)
            {
                var customer = _context.Users.FirstOrDefault(u => u.Id == userId.Value);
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
                string email = HttpContext.Session.GetString("CustomerEmail");
                if (!string.IsNullOrEmpty(email))
                {
                    var lastOrder = _context.Orders
                        .Where(o => o.CustomerEmail == email)
                        .OrderByDescending(o => o.OrderDate)
                        .FirstOrDefault();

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
            var products = _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionary(p => p.Id, p => p);

            ViewBag.Products = products;
            ViewBag.Cart = cart;

            return View(cart);
        }



        // ===============================
        // Place Order
        // ===============================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PlaceOrder(string name, string email, string phone, string address, string deliveryLocation)
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            var cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>("CartSession");
            if (cart == null || !cart.Any())
                return RedirectToAction("Index", "Products");

            // ✅ Validate delivery location against address
            bool isInsideDhaka = address.Contains("Dhaka", StringComparison.OrdinalIgnoreCase);

            if ((deliveryLocation == "Inside Dhaka" && !isInsideDhaka) ||
                (deliveryLocation == "Outside Dhaka" && isInsideDhaka))
            {
                ViewBag.ErrorMessage = deliveryLocation == "Inside Dhaka"
                    ? "❌ Your address is outside Dhaka. Please select the correct delivery location."
                    : "❌ Your address is inside Dhaka. Please select the correct delivery location.";

                // ✅ Keep previously entered values
                ViewBag.CustomerName = name;
                ViewBag.CustomerEmail = email;
                ViewBag.CustomerPhone = phone;
                ViewBag.CustomerAddress = address;
                ViewBag.SelectedDeliveryLocation = deliveryLocation;
                ViewBag.Cart = cart;

                var productIds = cart.Select(c => c.ProductId).ToList();
                ViewBag.Products = _context.Products
                                           .Where(p => productIds.Contains(p.Id))
                                           .ToDictionary(p => p.Id, p => p);

                return View("Checkout", cart);
            }

            decimal subtotal = cart.Sum(c => c.Price * c.Quantity);
            decimal deliveryCharge = deliveryLocation == "Inside Dhaka" ? 60 : 100;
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
                TrackingNumber = "ORD-" + DateTime.Now.ToString("yyyyMMddHHmmss")
            };

            _context.Orders.Add(order);
            _context.SaveChanges();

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

                var product = _context.Products.Find(item.ProductId);
                if (product != null)
                    product.Quantity -= item.Quantity;
            }

            _context.SaveChanges();

            if (!HttpContext.Session.Keys.Contains("UserEmail"))
                HttpContext.Session.SetString("CustomerEmail", email);

            HttpContext.Session.Remove("CartSession");

            TempData["Success"] = "✅ Your order has been placed successfully!";
            return RedirectToAction("OrderConfirmation", new { id = order.OrderId });
        }




        // ===============================
        // Order Confirmation / My Orders
        // ===============================
        public IActionResult OrderConfirmation(int id)
        {
            var order = _context.Orders
                                .Include(o => o.OrderItems)
                                .ThenInclude(oi => oi.Product)
                                .FirstOrDefault(o => o.OrderId == id);

            if (order == null) return NotFound();

            return View(order);
        }


        public IActionResult MyOrders()
        {
            if (!IsUserLoggedIn())
                return RedirectToAction("Login", "Account");

            string email = HttpContext.Session.GetString("UserEmail") ?? HttpContext.Session.GetString("CustomerEmail");
            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "No orders found. Please place an order first.";
                return RedirectToAction("Index", "Products");
            }

            var orders = _context.Orders
                                 .Include(o => o.OrderItems)
                                 .Where(o => o.CustomerEmail == email)
                                 .OrderByDescending(o => o.OrderDate)
                                 .ToList();

            return View(orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cancel(int id)
        {
            var order = _context.Orders.FirstOrDefault(o => o.OrderId == id);
            if (order == null) return NotFound();

            if (order.Status == "Pending" || order.Status == "Processing")
            {
                order.Status = "Cancelled";
                _context.SaveChanges();
            }

            return RedirectToAction("MyOrders");
        }

        // ===============================
        // Admin: Manage Orders
        // ===============================
        public IActionResult Manage()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var orders = _context.Orders
                                 .Include(o => o.OrderItems)
                                 .ThenInclude(oi => oi.Product)
                                 .OrderByDescending(o => o.OrderDate)
                                 .ToList();

            return View(orders);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var order = _context.Orders
                                .Include(o => o.OrderItems)
                                .FirstOrDefault(o => o.OrderId == id);
            if (order == null) return NotFound();

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Order model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (id != model.OrderId) return BadRequest();

            if (ModelState.IsValid)
            {
                var order = _context.Orders.Find(id);
                if (order == null) return NotFound();

                order.Status = model.Status;
                order.CustomerName = model.CustomerName;
                order.CustomerEmail = model.CustomerEmail;
                order.CustomerPhone = model.CustomerPhone;
                order.CustomerAddress = model.CustomerAddress;

                _context.SaveChanges();
                TempData["Success"] = "✅ Order updated successfully!";
                return RedirectToAction("Manage");
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var order = _context.Orders
                                .Include(o => o.OrderItems)
                                .FirstOrDefault(o => o.OrderId == id);
            if (order == null) return NotFound();

            _context.OrderItems.RemoveRange(order.OrderItems);
            _context.Orders.Remove(order);
            _context.SaveChanges();

            TempData["Success"] = "✅ Order deleted successfully!";
            return RedirectToAction("Manage");
        }

        public IActionResult Print(int id)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var order = _context.Orders
                                .Include(o => o.OrderItems)
                                .FirstOrDefault(o => o.OrderId == id);
            if (order == null) return NotFound();

            return View(order);
        }

        // ===============================
        // Feedback Functionality
        // ===============================
        [HttpGet]
        public IActionResult Feedback(int orderId)
        {
            var order = _context.Orders.FirstOrDefault(o => o.OrderId == orderId);
            if (order == null) return NotFound();

            // Ensure feedback only from the customer
            var email = HttpContext.Session.GetString("UserEmail") ?? HttpContext.Session.GetString("CustomerEmail");
            if (order.CustomerEmail != email)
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
        public IActionResult Feedback(Feedback model)
        {
            if (!ModelState.IsValid)
                return View(model);

            _context.Feedbacks.Add(model);
            _context.SaveChanges();

            TempData["Success"] = "✅ Thank you for your feedback!";
            return RedirectToAction("OrderConfirmation", new { id = model.OrderId });
        }


        public IActionResult Feedbacks()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var feedbacks = _context.Feedbacks
                                    .Include(f => f.Order)
                                    .OrderByDescending(f => f.CreatedAt)
                                    .ToList();
            return View(feedbacks);
        }
    }
}
