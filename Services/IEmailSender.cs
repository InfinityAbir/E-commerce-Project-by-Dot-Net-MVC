using System.Threading.Tasks;

namespace Ecommerce.Services
{
    public interface IEmailSender
    {
        Task SendEmailAsync(string toEmail, string subject, string body);
    }
}
