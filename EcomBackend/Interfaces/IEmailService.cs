using System.Threading.Tasks;

namespace EcomBackend.Auth.Services.Interfaces
{
    public interface IEmailService
    {
        Task SendPasswordResetEmailAsync(string toEmail, string toName, string resetLink);
        Task SendEmailAsync(string toEmail, string subject, string htmlBody);
        Task SendLowStockAlertAsync(string productName, string sku, int currentStock, int threshold);
    }
}
