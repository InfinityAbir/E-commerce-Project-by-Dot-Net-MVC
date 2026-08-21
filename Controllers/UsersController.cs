using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Ecommerce.Helpers;
using Ecommerce.Models;
using Ecommerce.Models.ViewModels;
using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Controllers
{
    public class UsersController : Controller
    {
        private readonly EcommerceDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public UsersController(EcommerceDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<IActionResult> Dashboard()
        {
            var user = await _currentUser.GetCurrentUserAsync();
            if (user == null)
                return RedirectToAction("Login", "Account");

            return View(user);
        }

        // GET: Users
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            var usersQuery = _context.Users.AsNoTracking().OrderBy(u => u.Name);
            int totalItems = await usersQuery.CountAsync();
            var users = await usersQuery.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            return View(users);
        }

        // GET: Users/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            if (id == null)
                return NotFound();

            var targetUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (targetUser == null)
                return NotFound();

            return View(targetUser);
        }

        // GET: Users/Create
        public async Task<IActionResult> Create()
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            return View();
        }

        // POST: Users/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,Email,Password,Phone,Address,Role")] User user)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                // Hash the password before saving
                if (!string.IsNullOrEmpty(user.Password))
                    user.Password = PasswordHelper.HashPassword(user.Password);

                _context.Add(user);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(user);
        }

        // GET: Users/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            if (id == null)
                return NotFound();

            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound();

            // Map User to EditUserViewModel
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

        // POST: Users/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditUserViewModel model)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            if (id != model.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                    return NotFound();

                user.Name = model.Name;
                user.Email = model.Email;
                user.Phone = model.Phone;
                user.Address = model.Address;

                if (!string.IsNullOrEmpty(model.Password))
                    user.Password = PasswordHelper.HashPassword(model.Password);

                user.Role = model.Role;

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        // GET: Users/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            if (id == null)
                return NotFound();

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (user == null)
                return NotFound();

            ViewBag.AdminCount = await _context.Users.CountAsync(u => u.Role == Role.Admin);

            return View(user);
        }

        // POST: Users/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!await _currentUser.IsAdminAsync())
                return RedirectToAction("Login", "Account");

            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound();

            var adminCount = await _context.Users.CountAsync(u => u.Role == Role.Admin);

            if (user.Role == Role.Admin && adminCount <= 1)
            {
                TempData["Error"] = "Cannot delete the only admin user.";
                return RedirectToAction(nameof(Index));
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "User deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
