using System;
using System.Linq;
using System.Threading.Tasks;
using EcomBackend.Models;                 // ⚠ change to your actual Models namespace
using Microsoft.EntityFrameworkCore;
using ShopZoneAdmin.Api.DTOs;              // ⚠ change to your actual DTOs namespace
using ShopZoneAdmin.Api.Interfaces;        // ⚠ change to your actual Interfaces namespace

namespace ShopZoneAdmin.Api.Services       // ⚠ change to your actual Services namespace
{
    /// <summary>
    /// Self-contained — only depends on your DbContext, no custom base classes.
    /// Powers Reports.tsx entirely from real Orders / Inventory / Product rows.
    /// </summary>
    public class ReportService : IReportService
    {
        // Literal status values used by the DB (varchar columns, e.g. orders.payment_status).
        private const string PaymentStatusPaid = "paid";

        private readonly AppDbContext _db;   // ⚠ change AppDbContext to your actual DbContext class name

        public ReportService(AppDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Builds the "Daily Sales" (today, 2-hour buckets), "Weekly Sales" (last 7 days)
        /// and "Inventory Report" (stock health per category) tabs in Reports.tsx.
        /// </summary>
        public async Task<ReportsPageDto> GetReportsPageAsync()
        {
            var today = DateTime.UtcNow.Date;
            var weekAgo = today.AddDays(-6);

            // ── Daily Sales: today's orders bucketed into 2-hour slots (6am..10pm) ──
            var todaysOrders = await _db.Orders
                .Where(o => o.CreatedAt >= today && o.CreatedAt < today.AddDays(1))
                .ToListAsync();

            int[] bucketStartHours = { 6, 8, 10, 12, 14, 16, 18, 20, 22 };
            string[] bucketLabels = { "6am", "8am", "10am", "12pm", "2pm", "4pm", "6pm", "8pm", "10pm" };

            int BucketOf(int hour)
            {
                var idx = 0;
                for (var i = 0; i < bucketStartHours.Length; i++)
                    if (hour >= bucketStartHours[i]) idx = i;
                return idx;
            }

            var daily = Enumerable.Range(0, bucketLabels.Length).Select(i =>
            {
                var bucketOrders = todaysOrders.Where(o => BucketOf(o.CreatedAt.Hour) == i).ToList();
                return new DailySalesPointDto
                {
                    Hour = bucketLabels[i],
                    Revenue = bucketOrders.Sum(o => o.TotalAmount),
                    Orders = bucketOrders.Count
                };
            }).ToList();

            // ── Weekly Sales: last 7 calendar days ──
            var weekOrders = await _db.Orders
                .Where(o => o.CreatedAt >= weekAgo && o.CreatedAt < today.AddDays(1))
                .ToListAsync();

            var weekly = Enumerable.Range(0, 7).Select(offset =>
            {
                var day = weekAgo.AddDays(offset);
                var dayOrders = weekOrders.Where(o => o.CreatedAt.Date == day).ToList();
                var revenue = dayOrders.Sum(o => o.TotalAmount);
                return new WeeklySalesPointDto
                {
                    Day = day.ToString("ddd MMM d"),
                    Revenue = revenue,
                    Orders = dayOrders.Count,
                    AvgOrder = dayOrders.Count == 0 ? 0 : Math.Round(revenue / dayOrders.Count, 2)
                };
            }).ToList();

            // ── Inventory Report: stock health grouped by category ──
            var products = await _db.Products
                .Include(p => p.Category)
                .Include(p => p.Inventory)
                .ToListAsync();

            var inventory = products
                .GroupBy(p => p.Category.Name)
                .Select(g => new InventoryCategoryReportDto
                {
                    Category = g.Key,
                    Total = g.Count(),
                    InStock = g.Count(p => p.Inventory != null && p.Inventory.Quantity > p.Inventory.LowStockThreshold),
                    LowStock = g.Count(p => p.Inventory != null && p.Inventory.Quantity > 0 && p.Inventory.Quantity <= p.Inventory.LowStockThreshold),
                    OutOfStock = g.Count(p => p.Inventory == null || p.Inventory.Quantity == 0),
                    Value = g.Sum(p => p.Price * (p.Inventory != null ? p.Inventory.Quantity : 0))
                })
                .OrderByDescending(c => c.Total)
                .ToList();

            return new ReportsPageDto { Daily = daily, Weekly = weekly, Inventory = inventory };
        }

        /// <summary>Optional — a generic date-range sales summary. Delete this method (and its
        /// interface line + the ReportSummaryDto/SalesReportPointDto/TopProductDto types) if
        /// you don't need it anywhere else.</summary>
        public async Task<ReportSummaryDto> GetSalesReportAsync(DateTime from, DateTime to)
        {
            var orders = await _db.Orders
                .Where(o => o.CreatedAt >= from && o.CreatedAt <= to && o.PaymentStatus == PaymentStatusPaid)
                .ToListAsync();

            var trend = orders.GroupBy(o => o.CreatedAt.Date)
                .OrderBy(g => g.Key)
                .Select(g => new SalesReportPointDto { Label = g.Key.ToString("MMM d"), Revenue = g.Sum(o => o.TotalAmount), Orders = g.Count() })
                .ToList();

            var orderIds = orders.Select(o => o.Id).ToList();
            var items = await _db.OrderItems.Where(i => orderIds.Contains(i.OrderId)).ToListAsync();

            var topProducts = items.GroupBy(i => i.ProductNameSnapshot)
                .Select(g => new TopProductDto { Name = g.Key, UnitsSold = g.Sum(i => i.Quantity), Revenue = g.Sum(i => i.TotalPrice) })
                .OrderByDescending(p => p.Revenue).Take(10).ToList();

            var newCustomers = await _db.Users.CountAsync(u => u.CreatedAt >= from && u.CreatedAt <= to);

            return new ReportSummaryDto
            {
                TotalRevenue = orders.Sum(o => o.TotalAmount),
                TotalOrders = orders.Count,
                AverageOrderValue = orders.Count == 0 ? 0 : orders.Average(o => o.TotalAmount),
                NewCustomers = newCustomers,
                Trend = trend,
                TopProducts = topProducts
            };
        }
    }
}