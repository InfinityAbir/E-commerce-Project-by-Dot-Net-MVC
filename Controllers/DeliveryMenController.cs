using System.Threading.Tasks;
using Ecommerce.Helpers;
using Ecommerce.Models;
using Ecommerce.Models.ViewModels;
using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Controllers
{
    // Admin-only CRUD for delivery-man accounts. Deliberately mirrors
    // UsersController's shape (delivery men ARE users, just filtered/
    // defaulted to Role.DeliveryMan) rather than introducing a separate
    // profile table.
    public class DeliveryMenController : Controller
    {
        private readonly EcommerceDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public DeliveryMenController(EcommerceDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<IActionResult> Index()
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            var deliveryMen = await _context.Users
                .AsNoTracking()
                .Where(u => u.Role == Role.DeliveryMan)
                .OrderBy(u => u.Name)
                .ToListAsync();

            return View(deliveryMen);
        }

        public async Task<IActionResult> Create()
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Email,Password,Phone,Address")] User user)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            user.Role = Role.DeliveryMan;

            if (ModelState.IsValid)
            {
                if (!string.IsNullOrEmpty(user.Password))
                    user.Password = PasswordHelper.HashPassword(user.Password);

                _context.Add(user);
                await _context.SaveChangesAsync();
                TempData["Success"] = "✅ Delivery man account created.";
                return RedirectToAction(nameof(Index));
            }
            return View(user);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            if (id == null) return NotFound();

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == Role.DeliveryMan);
            if (user == null) return NotFound();

            var model = new EditUserViewModel
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Phone = user.Phone,
                Address = user.Address,
                Role = user.Role
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditUserViewModel model)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            if (id != model.Id) return NotFound();

            if (ModelState.IsValid)
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == Role.DeliveryMan);
                if (user == null) return NotFound();

                user.Name = model.Name;
                user.Email = model.Email;
                user.Phone = model.Phone;
                user.Address = model.Address;

                if (!string.IsNullOrEmpty(model.Password))
                    user.Password = PasswordHelper.HashPassword(model.Password);

                await _context.SaveChangesAsync();
                TempData["Success"] = "✅ Delivery man account updated.";
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            if (id == null) return NotFound();

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id && u.Role == Role.DeliveryMan);
            if (user == null) return NotFound();

            ViewBag.ActiveDeliveryCount = await _context.Orders
                .CountAsync(o => o.AssignedDeliveryManId == id &&
                    (o.Status == "Processing" || o.Status == "Shipped" || o.Status == "OutForDelivery"));

            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == Role.DeliveryMan);
            if (user == null) return NotFound();

            // Unassign any orders still pointing at this delivery man rather
            // than leaving a dangling reference (the FK is SetNull on delete
            // at the DB level too, but do it explicitly here for clarity).
            var assignedOrders = await _context.Orders.Where(o => o.AssignedDeliveryManId == id).ToListAsync();
            foreach (var order in assignedOrders)
                order.AssignedDeliveryManId = null;

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "✅ Delivery man account deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}
