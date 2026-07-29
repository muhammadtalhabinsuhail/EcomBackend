using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class AdminPasswordReset
{
    public int Id { get; set; }

    public int AdminId { get; set; }

    public string Token { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }

    public DateTime? UsedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual AdminUser Admin { get; set; } = null!;
}
