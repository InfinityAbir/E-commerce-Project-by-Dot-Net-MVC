using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;

namespace Ecommerce.Services
{
    public class SmtpEmailSender : IEmailSender
    {
        private readonly SmtpOptions _options;

        public SmtpEmailSender(IOptions<SmtpOptions> options)
        {
            _options = options.Value;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            if (string.IsNullOrWhiteSpace(_options.Username))
                throw new Exception("SMTP 'From' address is not configured.");

            if (string.IsNullOrWhiteSpace(toEmail))
                throw new Exception("Recipient email address is null or empty.");

            var mail = new MailMessage
            {
                From = new MailAddress(_options.Username),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            mail.To.Add(toEmail);

            using var smtp = new SmtpClient(_options.Host, _options.Port)
            {
                Credentials = new NetworkCredential(_options.Username, _options.Password),
                EnableSsl = _options.EnableSSL
            };

            await smtp.SendMailAsync(mail);
        }
    }
}
