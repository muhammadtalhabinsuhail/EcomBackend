using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public int? ProductId { get; set; }

    public string ProductNameSnapshot { get; set; } = null!;

    public string? ProductImageSnapshot { get; set; }

    public string? ProductSkuSnapshot { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal? OriginalUnitPrice { get; set; }

    public decimal TotalPrice { get; set; }

    public virtual Order Order { get; set; } = null!;

    public virtual Product? Product { get; set; }
}
