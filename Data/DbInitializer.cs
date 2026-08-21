using System.Linq;
using Ecommerce.Helpers;
using Ecommerce.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Ecommerce
{
    public static class DbInitializer
    {
        public static void Seed(EcommerceDbContext context, IConfiguration configuration, ILogger logger)
        {
            context.Database.EnsureCreated();

            // Create default Admin if none exists
            if (!context.Users.Any(u => u.Role == Role.Admin))
            {
                var email = configuration["Admin:Email"] ?? "admin@yourapp.com";
                var password = configuration["Admin:Password"] ?? "123456";

                if (configuration["Admin:Password"] == null)
                {
                    logger.LogWarning(
                        "No Admin:Password configured - seeding the default demo admin credential. " +
                        "Set the Admin:Email / Admin:Password configuration (or ADMIN__EMAIL / ADMIN__PASSWORD " +
                        "environment variables) before exposing this app publicly.");
                }

                var admin = new User
                {
                    Name = "Admin",
                    Email = email,
                    Password = PasswordHelper.HashPassword(password),
                    Role = Role.Admin
                };

                context.Users.Add(admin);
                context.SaveChanges();
            }
        }
    }
}
