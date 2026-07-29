using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class AdminNotificationPref
{
    public int Id { get; set; }

    public int AdminId { get; set; }

    public bool NewOrders { get; set; }

    public bool LowStockAlerts { get; set; }

    public bool NewCustomerSignups { get; set; }

    public bool DailyReport { get; set; }

    public bool SystemAlerts { get; set; }

    public virtual AdminUser Admin { get; set; } = null!;
}
