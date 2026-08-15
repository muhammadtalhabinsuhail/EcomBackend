using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EcomBackend.Dtos;
using EcomBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace EcomBackend.Services;

public class NotificationService : INotificationService
{
    private static readonly HashSet<string> ValidTypes = new()
    {
        "order", "inventory", "customer", "system", "report"
    };

    private readonly AppDbContext _db;

    public NotificationService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<NotificationListDto> GetNotificationsAsync(int adminId, string filter, CancellationToken ct = default)
    {
        filter = (filter ?? "all").ToLowerInvariant();

        // Base query: every notification, left-joined against this admin's read receipts.
        var query =
            from n in _db.Notifications.AsNoTracking()
            join r in _db.NotificationReads.AsNoTracking()
                    .Where(r => r.AdminId == adminId)
                on n.Id equals r.NotificationId into reads
            from r in reads.DefaultIfEmpty()
            select new NotificationDto
            {
                Id = n.Id,
                Type = n.Type,
                Title = n.Title,
                Message = n.Message,
                ReferenceType = n.ReferenceType,
                ReferenceId = n.ReferenceId,
                CreatedAt = n.CreatedAt,
                IsRead = r != null
            };

        if (filter == "unread")
        {
            query = query.Where(x => !x.IsRead);
        }
        else if (filter != "all" && ValidTypes.Contains(filter))
        {
            query = query.Where(x => x.Type == filter);
        }

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(ct);

        var unreadCount = await GetUnreadCountAsync(adminId, ct);
        var totalCount = await _db.Notifications.CountAsync(ct);

        return new NotificationListDto
        {
            Items = items,
            UnreadCount = unreadCount,
            TotalCount = totalCount
        };
    }

    public async Task<int> GetUnreadCountAsync(int adminId, CancellationToken ct = default)
    {
        return await _db.Notifications.AsNoTracking()
            .Where(n => !_db.NotificationReads.Any(r => r.NotificationId == n.Id && r.AdminId == adminId))
            .CountAsync(ct);
    }

    public async Task MarkAsReadAsync(int adminId, int notificationId, CancellationToken ct = default)
    {
        var exists = await _db.Notifications.AsNoTracking()
            .AnyAsync(n => n.Id == notificationId, ct);
        if (!exists)
        {
            throw new KeyNotFoundException($"Notification {notificationId} not found.");
        }

        var alreadyRead = await _db.NotificationReads.AsNoTracking()
            .AnyAsync(r => r.NotificationId == notificationId && r.AdminId == adminId, ct);

        if (!alreadyRead)
        {
            _db.NotificationReads.Add(new NotificationRead
            {
                NotificationId = notificationId,
                AdminId = adminId,
                ReadAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task MarkAllAsReadAsync(int adminId, CancellationToken ct = default)
    {
        var unreadIds = await _db.Notifications.AsNoTracking()
            .Where(n => !_db.NotificationReads.Any(r => r.NotificationId == n.Id && r.AdminId == adminId))
            .Select(n => n.Id)
            .ToListAsync(ct);

        if (unreadIds.Count == 0) return;

        var now = DateTime.UtcNow;
        var newReads = unreadIds.Select(id => new NotificationRead
        {
            NotificationId = id,
            AdminId = adminId,
            ReadAt = now
        });

        _db.NotificationReads.AddRange(newReads);
        await _db.SaveChangesAsync(ct);
    }


    public async Task NotifyAsync(string type, string title, string message, string? referenceType = null, int? referenceId = null)
    {
        _db.Notifications.Add(new Notification
        {
            Type = type,
            Title = title,
            Message = message,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            CreatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync();
    }


}
