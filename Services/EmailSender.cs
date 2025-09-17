using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace Ecommerce.Services
{
    public class EmailSender : IEmailSender
    {
        private readonly string _smtpServer = "smtp.gmail.com";
        private readonly int _port = 587;
        private readonly string _fromEmail = "yourgmail@gmail.com";
        private readonly string _password = "your-app-password"; // use Gmail App Password

        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            using (var client = new SmtpClient(_smtpServer, _port))
            {
                client.Credentials = new NetworkCredential(_fromEmail, _password);
                client.EnableSsl = true;

                var mailMessage = new MailMessage(_fromEmail, toEmail, subject, body)
                {
                    IsBodyHtml = true // 👈 THIS is the key
                };

                await client.SendMailAsync(mailMessage);
            }
        }
    }
}
