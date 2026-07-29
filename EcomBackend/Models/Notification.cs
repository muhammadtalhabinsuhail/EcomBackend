using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class Notification
{
    public int Id { get; set; }

    public string Type { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string Message { get; set; } = null!;

    public string? ReferenceType { get; set; }

    public int? ReferenceId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<NotificationRead> NotificationReads { get; set; } = new List<NotificationRead>();
}
