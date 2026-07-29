using System.Collections.Generic;

namespace ShopZoneAdmin.Api.DTOs   // ⚠ change this to match the namespace your other DTOs use
{
    // ═══════════════════════════════════════════════════════════════════════
    //  DTOs used by GET /api/admin/reports/page  (Reports.tsx — 3 tabs)
    // ═══════════════════════════════════════════════════════════════════════

    public class DailySalesPointDto
    {
        public string Hour { get; set; } = null!;   // "6am", "8am", ... bucket label
        public decimal Revenue { get; set; }
        public int Orders { get; set; }
    }

    public class WeeklySalesPointDto
    {
        public string Day { get; set; } = null!;     // "Mon Jul 21"
        public decimal Revenue { get; set; }
        public int Orders { get; set; }
        public decimal AvgOrder { get; set; }
    }

    public class InventoryCategoryReportDto
    {
        public string Category { get; set; } = null!;
        public int Total { get; set; }
        public int InStock { get; set; }
        public int LowStock { get; set; }
        public int OutOfStock { get; set; }
        public decimal Value { get; set; }
    }

    /// <summary>Everything Reports.tsx needs, in one round-trip.</summary>
    public class ReportsPageDto
    {
        public List<DailySalesPointDto> Daily { get; set; } = new();
        public List<WeeklySalesPointDto> Weekly { get; set; } = new();
        public List<InventoryCategoryReportDto> Inventory { get; set; } = new();
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  DTOs used by GET /api/admin/reports?from=...&to=...  (generic date-range summary)
    //  Optional — only needed if you keep GetSalesReportAsync(from, to) below.
    // ═══════════════════════════════════════════════════════════════════════

    public class SalesReportPointDto
    {
        public string Label { get; set; } = null!;   // e.g. "Jul 27"
        public decimal Revenue { get; set; }
        public int Orders { get; set; }
    }

    public class TopProductDto
    {
        public string Name { get; set; } = null!;
        public int UnitsSold { get; set; }
        public decimal Revenue { get; set; }
    }

    public class ReportSummaryDto
    {
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public decimal AverageOrderValue { get; set; }
        public int NewCustomers { get; set; }
        public List<SalesReportPointDto> Trend { get; set; } = new();
        public List<TopProductDto> TopProducts { get; set; } = new();
    }
}