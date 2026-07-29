using System;
using System.Collections.Generic;

namespace EcomBackend.Dtos;

/// <summary>
/// A single notification row, shaped for the admin panel.
/// `Type` is always one of: order | inventory | customer | system | report
/// (matches the notifications.type CHECK constraint in the DB).
/// </summary>
public class NotificationDto
{
    public int Id { get; set; }
    public string Type { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Message { get; set; } = null!;
    public string? ReferenceType { get; set; }   // e.g. "order", "product", "customer"
    public int? ReferenceId { get; set; }        // PK of the referenced row
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }             // derived from notification_reads for the current admin
}

/// <summary>
/// Response for GET /notifications — the page's data plus the counts
/// needed to drive the sidebar badge and header bell.
/// </summary>
public class NotificationListDto
{
    public List<NotificationDto> Items { get; set; } = new();
    public int UnreadCount { get; set; }
    public int TotalCount { get; set; }
}
