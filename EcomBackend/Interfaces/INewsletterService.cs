using EcomBackend.DTOs.Home;

namespace EcomBackend.Services.Interfaces;

public interface INewsletterService
{
    /// <summary>Returns (success, message) so the controller can turn it
    /// straight into an ApiResponse without a try/catch of its own.</summary>
    Task<(bool Success, string Message)> SubscribeAsync(NewsletterSubscribeDto dto);
}
