using System;
using System.Linq;
using System.Threading.Tasks;
using Ecommerce.Helpers;
using Ecommerce.Models;
using Ecommerce.Models.ViewModels;
using Ecommerce.Models.ViewModels.Account;
using Ecommerce.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Controllers
{
    public class AccountController : Controller
    {
        private readonly EcommerceDbContext _context;
        private readonly IEmailSender _emailSender;

        public AccountController(EcommerceDbContext context, IEmailSender emailSender)
        {
            _context = context;
            _emailSender = emailSender;
        }

        #region Login / Logout

        [HttpGet]
        public IActionResult Login() => View(new LoginViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Error = "Please fill all fields correctly.";
                return View(model);
            }

            var email = model.Email?.Trim().ToLower();
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == email);

            if (user != null && PasswordHelper.VerifyPassword(model.Password, user.Password))
            {
                HttpContext.Session.SetInt32("UserId", user.Id);
                HttpContext.Session.SetString("UserRole", user.Role.ToString());
                HttpContext.Session.SetString("UserName", user.Name);
                HttpContext.Session.SetString("UserEmail", user.Email);

                return user.Role == Role.Admin
                    ? RedirectToAction("Dashboard", "Admin")
                    : RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Invalid email or password";
            return View(model);
        }

        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        #endregion

        #region Register

        [HttpGet]
        public IActionResult Register() => View(new RegisterViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Error = "Please correct the errors below.";
                return View(model);
            }

            if (_context.Users.Any(u => u.Email.ToLower() == model.Email.ToLower()))
            {
                ViewBag.Error = "Email already registered.";
                return View(model);
            }

            var user = new User
            {
                Name = model.Name,
                Email = model.Email,
                Phone = model.Phone,
                Address = model.Address,
                Password = PasswordHelper.HashPassword(model.Password),
                Role = Role.Customer
            };

            _context.Users.Add(user);
            _context.SaveChanges();

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("UserRole", user.Role.ToString());
            HttpContext.Session.SetString("UserName", user.Name);
            HttpContext.Session.SetString("UserEmail", user.Email);

            return RedirectToAction("Index", "Home");
        }

        #endregion

        #region Forgot / Reset Password

        [HttpGet]
        public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == model.Email.ToLower());
            if (user == null)
            {
                ViewBag.Error = "No user registered with this email.";
                return View(model);
            }

            var token = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
            HttpContext.Session.SetString($"ResetToken_{user.Email}", token);

            var resetLink = Url.Action("ResetPassword", "Account", new { email = user.Email, token }, Request.Scheme);

            var body = $@"
    <!DOCTYPE html>
    <html>
    <head>
      <meta charset='UTF-8'>
      <style>
        body {{ font-family: Arial, sans-serif; background-color: #f4f4f4; padding: 20px; }}
        .container {{ max-width: 600px; margin: auto; background: #ffffff; padding: 20px; border-radius: 8px; }}
        h2 {{ color: #333333; }}
        p {{ font-size: 14px; color: #555555; }}
        .btn {{
          display: inline-block;
          padding: 12px 20px;
          margin-top: 20px;
          background-color: #007bff;
          color: #ffffff !important;
          text-decoration: none;
          border-radius: 5px;
          font-weight: bold;
        }}
        .footer {{ margin-top: 30px; font-size: 12px; color: #999999; text-align: center; }}
      </style>
    </head>
    <body>
      <div class='container'>
        <h2>Password Reset Request</h2>
        <p>Hello {user.Name},</p>
        <p>You requested to reset your password for your <strong>Ma Mamata Store</strong> account.</p>
        <p>Please click the button below to reset your password:</p>
        <a href='{resetLink}' class='btn'>Reset Password</a>
        <p>If you didn’t request this, you can safely ignore this email.</p>
        <div class='footer'>
          &copy; {DateTime.Now.Year} Ma Mamata Store. All rights reserved.
        </div>
      </div>
    </body>
    </html>";

            try
            {
                await _emailSender.SendEmailAsync(user.Email, "Reset Password", body);
                ViewBag.Message = "Password reset link sent to your email.";
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"Failed to send email: {ex.Message}";
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult ResetPassword(string email, string token)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
                return RedirectToAction("Login");

            return View(new ResetPasswordViewModel { Email = email, Token = token });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var sessionToken = HttpContext.Session.GetString($"ResetToken_{model.Email}");
            if (sessionToken == null || sessionToken != model.Token)
            {
                ViewBag.Error = "Invalid or expired token.";
                return View(model);
            }

            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == model.Email.ToLower());
            if (user == null)
            {
                ViewBag.Error = "User not found.";
                return View(model);
            }

            user.Password = PasswordHelper.HashPassword(model.NewPassword);
            _context.SaveChanges();
            HttpContext.Session.Remove($"ResetToken_{model.Email}");

            ViewBag.Message = "Password reset successful. You can now login.";
            return RedirectToAction("Login");
        }

        #endregion

        #region Customer Profile

        [HttpGet]
        public IActionResult Profile()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login");

            var user = _context.Users.FirstOrDefault(u => u.Id == userId.Value);
            if (user == null)
                return NotFound();

            return View(user);
        }

        [HttpGet]
        public IActionResult EditProfile()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login");

            var user = _context.Users.FirstOrDefault(u => u.Id == userId.Value);
            if (user == null)
                return NotFound();

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditProfile(User model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login");

            if (!ModelState.IsValid)
                return View(model);

            var user = _context.Users.FirstOrDefault(u => u.Id == userId.Value);
            if (user == null)
                return NotFound();

            user.Name = model.Name;
            user.Email = model.Email;
            user.Phone = model.Phone;
            user.Address = model.Address;

            _context.SaveChanges();

            // Persist message across redirect
            TempData["Message"] = "✅ Profile updated successfully!";

            // Update session
            HttpContext.Session.SetString("UserName", user.Name);

            // Redirect to profile page
            return View(user);
        }


        #endregion

        #region Change Password

        [HttpGet]
        public IActionResult ChangePassword()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login");

            return View(new ChangePasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePassword(ChangePasswordViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login");

            if (!ModelState.IsValid)
                return View(model);

            var user = _context.Users.FirstOrDefault(u => u.Id == userId.Value);
            if (user == null)
                return NotFound();

            if (!PasswordHelper.VerifyPassword(model.CurrentPassword, user.Password))
            {
                ModelState.AddModelError("", "Current password is incorrect.");
                return View(model);
            }

            if (model.NewPassword != model.ConfirmPassword)
            {
                ModelState.AddModelError("", "New password and confirmation do not match.");
                return View(model);
            }

            user.Password = PasswordHelper.HashPassword(model.NewPassword);
            _context.SaveChanges();

            ViewBag.Message = "Password changed successfully.";
            return View(new ChangePasswordViewModel());
        }

        #endregion

        #region Admin: Edit User

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (!await IsAdminAsync())
                return RedirectToAction("Login", "Account");

            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound();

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
            if (!await IsAdminAsync())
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
                return RedirectToAction(nameof(Index), "Users");
            }

            return View(model);
        }

        #endregion

        #region Helpers

        private async Task<bool> IsAdminAsync()
        {
            var role = HttpContext.Session.GetString("UserRole");
            return await Task.FromResult(role == Role.Admin.ToString());
        }

        #endregion
    }
}
