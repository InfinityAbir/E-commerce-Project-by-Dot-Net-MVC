using System.Threading.Tasks;
using Ecommerce.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Services
{
    // Single source of truth for "who is the current session user / are they an admin".
    // Replaces the several drifting per-controller copies that used to exist.
    public class CurrentUserService : ICurrentUserService
    {
        private readonly EcommerceDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(EcommerceDbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        private ISession? Session => _httpContextAccessor.HttpContext?.Session;

        public async Task<User?> GetCurrentUserAsync()
        {
            var userId = Session?.GetInt32("UserId");
            if (userId == null) return null;

            return await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value);
        }

        public async Task<bool> IsAdminAsync()
        {
            var user = await GetCurrentUserAsync();
            return user != null && user.Role == Role.Admin;
        }

        public async Task<bool> IsDeliveryManAsync()
        {
            var user = await GetCurrentUserAsync();
            return user != null && user.Role == Role.DeliveryMan;
        }

        public bool IsLoggedIn()
        {
            var session = Session;
            if (session == null) return false;

            return session.GetInt32("UserId") != null || session.Keys.Contains("CustomerEmail");
        }
    }
}
