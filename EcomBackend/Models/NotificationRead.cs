using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class NotificationRead
{
    public int Id { get; set; }

    public int NotificationId { get; set; }

    public int AdminId { get; set; }

    public DateTime ReadAt { get; set; }

    public virtual AdminUser Admin { get; set; } = null!;

    public virtual Notification Notification { get; set; } = null!;
}
