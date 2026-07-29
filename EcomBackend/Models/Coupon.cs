using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class Coupon
{
    public int Id { get; set; }

    public string Code { get; set; } = null!;

    public string? Description { get; set; }

    public string CouponType { get; set; } = null!;

    public decimal DiscountValue { get; set; }

    public decimal MinOrderAmount { get; set; }

    public decimal? MaxDiscountCap { get; set; }

    public int? MaxUses { get; set; }

    public int UsedCount { get; set; }

    public bool IsActive { get; set; }

    public DateTime? StartsAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<CouponUse> CouponUses { get; set; } = new List<CouponUse>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
