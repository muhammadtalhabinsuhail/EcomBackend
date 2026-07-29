using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class Payment
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public string PaymentMethod { get; set; } = null!;

    public string Status { get; set; } = null!;

    public decimal Amount { get; set; }

    public string? TransactionId { get; set; }

    public string? Gateway { get; set; }

    public string? GatewayResponse { get; set; }

    public DateTime AttemptedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public virtual Order Order { get; set; } = null!;
}
