using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class InventoryLog
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public int? AdminId { get; set; }

    public string ChangeType { get; set; } = null!;

    public int QuantityBefore { get; set; }

    public int QuantityDelta { get; set; }

    public int QuantityAfter { get; set; }

    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual AdminUser? Admin { get; set; }

    public virtual Product Product { get; set; } = null!;
}
