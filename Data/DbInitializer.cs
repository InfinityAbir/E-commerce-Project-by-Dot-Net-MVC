using System.Linq;
using Ecommerce.Helpers;
using Ecommerce.Models;

namespace Ecommerce
{
    public static class DbInitializer
    {
        public static void Seed(EcommerceDbContext context)
        {
            context.Database.EnsureCreated();

            // Create default Admin if none exists
            if (!context.Users.Any(u => u.Role == Role.Admin))
            {
                var admin = new User
                {
                    Name = "Admin",
                    Email = "admin@yourapp.com",
                    Password = PasswordHelper.HashPassword("123456"), // Default password
                    Role = Role.Admin
                };

                context.Users.Add(admin);
                context.SaveChanges();
            }
        }
    }
}
