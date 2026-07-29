using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using EcomBackend.Auth.Services.Interfaces;
using Microsoft.Extensions.Configuration;

namespace EcomBackend.Auth.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendPasswordResetEmailAsync(string toEmail, string toName, string resetLink)
        {
            var host = _config["Smtp:Host"];
            var port = int.TryParse(_config["Smtp:Port"], out var p) ? p : 587;
            var username = _config["Smtp:Username"];
            var password = _config["Smtp:Password"];
            var fromEmail = _config["Smtp:FromEmail"] ?? username;
            var fromName = _config["Smtp:FromName"] ?? "ShopZone";

            using var client = new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(username, password),
                EnableSsl = true
            };

            using var message = new MailMessage
            {
                From = new MailAddress(fromEmail!, fromName),
                Subject = "Reset your ShopZone password",
                IsBodyHtml = true,
                Body = $@"
                    <p>Hi {toName},</p>
                    <p>We received a request to reset your ShopZone password. This link expires in 30 minutes.</p>
                    <p><a href=""{resetLink}"">Reset your password</a></p>
                    <p>If you didn't request this, you can safely ignore this email.</p>"
            };
            message.To.Add(toEmail);

            await client.SendMailAsync(message);
        }



        public async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            // >>> INSERT YOUR SMTP CREDENTIALS IN appsettings.json under "EmailSettings" <<<
            var host = _config["EmailSettings:SmtpHost"];
            var port = int.Parse(_config["EmailSettings:SmtpPort"] ?? "587");
            var senderEmail = _config["EmailSettings:SenderEmail"];
            var senderPassword = _config["EmailSettings:SenderPassword"];
            var senderName = _config["EmailSettings:SenderName"] ?? "Ecom Admin";

            using var client = new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(senderEmail, senderPassword),
                EnableSsl = true
            };

            using var message = new MailMessage
            {
                From = new MailAddress(senderEmail!, senderName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(toEmail);

            await client.SendMailAsync(message);
        }

        public async Task SendLowStockAlertAsync(string productName, string sku, int currentStock, int threshold)
        {
            var adminEmail = _config["EmailSettings:AdminAlertEmail"];
            if (string.IsNullOrWhiteSpace(adminEmail)) return;

            var subject = $"⚠ Low Stock Alert: {productName}";
            var body = $@"
                <h3>Low Stock Warning</h3>
                <p><b>Product:</b> {productName} ({sku})</p>
                <p><b>Current Stock:</b> {currentStock}</p>
                <p><b>Threshold:</b> {threshold}</p>
                <p>Please restock soon to avoid running out.</p>";

            await SendEmailAsync(adminEmail, subject, body);
        }
    }

}

