using EcomBackend.DTOs.Home;
using EcomBackend.Models;
using EcomBackend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcomBackend.Services;

public class NewsletterService : INewsletterService
{
    private readonly AppDbContext _db;

    public NewsletterService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(bool Success, string Message)> SubscribeAsync(NewsletterSubscribeDto dto)
    {
        var email = dto.Email.Trim().ToLower();

        var existing = await _db.NewsletterSubscriptions.FirstOrDefaultAsync(n => n.Email == email);

        if (existing is not null)
        {
            if (existing.IsActive)
            {
                return (false, "This email is already subscribed.");
            }

            // Re-activate a previous unsubscribe instead of erroring (UNIQUE email constraint).
            existing.IsActive = true;
            existing.UnsubscribedAt = null;
            await _db.SaveChangesAsync();
            return (true, "Welcome back! You're subscribed again.");
        }

        _db.NewsletterSubscriptions.Add(new NewsletterSubscription
        {
            Email = email,
            IsActive = true,
            SubscribedAt = DateTime.UtcNow,
        });

        await _db.SaveChangesAsync();
        return (true, "You're subscribed! Check your inbox for your discount code.");
    }
}
