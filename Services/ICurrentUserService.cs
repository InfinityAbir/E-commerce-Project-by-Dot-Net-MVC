using System.Threading.Tasks;
using Ecommerce.Models;

namespace Ecommerce.Services
{
    public interface ICurrentUserService
    {
        Task<User?> GetCurrentUserAsync();
        Task<bool> IsAdminAsync();
        Task<bool> IsDeliveryManAsync();
        bool IsLoggedIn();
    }
}
