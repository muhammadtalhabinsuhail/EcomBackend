using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class OrderStatusHistory
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public string Status { get; set; } = null!;

    public string? Note { get; set; }

    public int? ChangedByAdminId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual AdminUser? ChangedByAdmin { get; set; }

    public virtual Order Order { get; set; } = null!;
}
