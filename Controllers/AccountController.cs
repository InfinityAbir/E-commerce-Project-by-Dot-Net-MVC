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
using Microsoft.Extensions.Logging;

namespace Ecommerce.Controllers
{
    public class AccountController : Controller
    {
        private const int MaxFailedLoginAttempts = 5;
        private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

        private readonly EcommerceDbContext _context;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<AccountController> _logger;

        public AccountController(EcommerceDbContext context, IEmailSender emailSender, ILogger<AccountController> logger)
        {
            _context = context;
            _emailSender = emailSender;
            _logger = logger;
        }

        #region Login / Logout

        [HttpGet]
        public IActionResult Login() => View(new LoginViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Error = "Please fill all fields correctly.";
                return View(model);
            }

            var email = model.Email?.Trim().ToLower();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email);

            if (user != null && user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTime.Now)
            {
                ViewBag.Error = "Too many failed attempts. Please try again in a few minutes.";
                return View(model);
            }

            if (user != null && PasswordHelper.VerifyPassword(model.Password, user.Password!))
            {
                user.AccessFailedCount = 0;
                user.LockoutEnd = null;
                await _context.SaveChangesAsync();

                HttpContext.Session.SetInt32("UserId", user.Id);
                HttpContext.Session.SetString("UserRole", user.Role.ToString());
                HttpContext.Session.SetString("UserName", user.Name);
                HttpContext.Session.SetString("UserEmail", user.Email);

                return user.Role switch
                {
                    Role.Admin => RedirectToAction("Dashboard", "Admin"),
                    Role.DeliveryMan => RedirectToAction("Dashboard", "Delivery"),
                    _ => RedirectToAction("Index", "Home")
                };
            }

            if (user != null)
            {
                user.AccessFailedCount++;
                if (user.AccessFailedCount >= MaxFailedLoginAttempts)
                {
                    user.LockoutEnd = DateTime.Now.Add(LockoutDuration);
                }
                await _context.SaveChangesAsync();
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
                // Generic message - don't confirm whether this email is registered.
                ViewBag.Error = "Unable to complete registration with the details provided.";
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

            // Always show the same message whether or not the account exists,
            // so this form can't be used to enumerate registered emails.
            ViewBag.Message = "If that email is registered, a password reset link has been sent.";

            if (user == null)
                return View(model);

            var token = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
            HttpContext.Session.SetString($"ResetToken_{user.Email}", token);

            var resetLink = Url.Action("ResetPassword", "Account", new { email = user.Email, token }, Request.Scheme);
            var (subject, body) = EmailTemplates.PasswordReset(user.Name, resetLink!);

            try
            {
                await _emailSender.SendEmailAsync(user.Email, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send password-reset email to {Email}", user.Email);
                // Keep the same generic message - don't leak SMTP/exception details to the client.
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
                ViewBag.Error = "Invalid or expired token.";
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
        public IActionResult EditProfile([Bind("Name,Email,Phone,Address")] User model)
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

            if (!PasswordHelper.VerifyPassword(model.CurrentPassword, user.Password!))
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
    }
}
