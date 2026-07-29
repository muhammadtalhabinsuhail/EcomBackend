using System;
using System.Threading.Tasks;
using ShopZoneAdmin.Api.DTOs;   // ⚠ change to match your DTOs namespace

namespace ShopZoneAdmin.Api.Interfaces   // ⚠ change to match your Interfaces namespace
{
    public interface IReportService
    {
        /// <summary>Backs Reports.tsx (Daily Sales / Weekly Sales / Inventory Report tabs).</summary>
        Task<ReportsPageDto> GetReportsPageAsync();

        /// <summary>Optional generic date-range summary — keep only if you use it elsewhere.</summary>
        Task<ReportSummaryDto> GetSalesReportAsync(DateTime from, DateTime to);
    }
}