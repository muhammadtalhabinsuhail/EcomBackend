using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class CustomerTierConfig
{
    public int Id { get; set; }

    public string TierName { get; set; } = null!;

    public decimal MinSpent { get; set; }

    public decimal? MaxSpent { get; set; }

    public string? ColorClass { get; set; }

    public short SortOrder { get; set; }
}
