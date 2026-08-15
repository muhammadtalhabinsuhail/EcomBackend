using System.Threading;
using System.Threading.Tasks;
using EcomBackend.Dtos;

namespace EcomBackend.Services;

public interface INotificationService
{
    /// <summary>
    /// filter: "all" | "unread" | "order" | "inventory" | "customer" | "system" | "report"
    /// </summary>
    Task<NotificationListDto> GetNotificationsAsync(int adminId, string filter, CancellationToken ct = default);

    Task<int> GetUnreadCountAsync(int adminId, CancellationToken ct = default);

    Task MarkAsReadAsync(int adminId, int notificationId, CancellationToken ct = default);

    Task MarkAllAsReadAsync(int adminId, CancellationToken ct = default);

    Task NotifyAsync(string type, string title, string message, string? referenceType = null, int? referenceId = null);
}
