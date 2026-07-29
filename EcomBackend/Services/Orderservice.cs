// =============================================================================
//  Services/OrderService.cs
//  NEW FILE — concrete implementation of IOrderService.
//
//  OOP pillars used here:
//   - Encapsulation : DB access + address-JSON parsing + id-formatting are all
//                      private/protected details hidden behind the public
//                      interface methods. Callers never see EF entities.
//   - Inheritance   : derives from BaseEntityService<Order>, reusing its
//                      protected Context field instead of redeclaring one.
//   - Polymorphism  : overrides Query() (runtime) and overloads
//                      UpdateOrderStatusAsync (compile-time).
//   - Abstraction   : only exposes what IOrderService declares.
// =============================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using EcomBackend.Dtos;
using EcomBackend.Interfaces;
using EcomBackend.Models;

namespace EcomBackend.Services
{
    public class OrderService : BaseEntityService<Order>, IOrderService
    {
        // Matches chk_orders_status in the database exactly.
        private static readonly string[] ValidStatuses =
            { "pending", "confirmed", "processing", "shipped", "delivered", "cancelled" };

        // Mirrors STATUS_FLOW in the frontend so the backend is the source of truth.
        private static readonly Dictionary<string, string> StatusFlow = new()
        {
            ["pending"] = "confirmed",
            ["confirmed"] = "processing",
            ["processing"] = "shipped",
            ["shipped"] = "delivered",
        };

        private const string DisplayPrefix = "SZ-";

        public OrderService(AppDbContext context) : base(context) { }

        // Polymorphism: override the base's plain Query() to always eager-load
        // everything the Orders admin screens need.
        protected override IQueryable<Order> Query() =>
            base.Query()
                .Include(o => o.User)
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p!.Brand)
                .Include(o => o.OrderStatusHistories);

        public async Task<PagedResultDto<OrderListItemDto>> GetOrdersAsync(OrderQueryDto query)
        {
            var q = Query();

            if (!string.IsNullOrWhiteSpace(query.Status) && !query.Status.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                var status = query.Status.Trim().ToLowerInvariant();
                q = q.Where(o => o.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim().ToLowerInvariant();
                q = q.Where(o =>
                    (DisplayPrefix + o.Id.ToString()).ToLower().Contains(term) ||
                    (o.User.FirstName + " " + o.User.LastName).ToLower().Contains(term) ||
                    o.User.Email.ToLower().Contains(term));
            }

            var totalCount = await q.CountAsync();
            var page = query.Page < 1 ? 1 : query.Page;
            var pageSize = query.PageSize < 1 ? 8 : query.PageSize;

            var orders = await q
                .OrderByDescending(o => o.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = orders.Select(ToListItemDto).ToList();

            return new PagedResultDto<OrderListItemDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
            };
        }

        public async Task<OrderDetailDto?> GetOrderByDisplayIdAsync(string displayId)
        {
            if (!TryParseDisplayId(displayId, out var id)) return null;

            var order = await Query().FirstOrDefaultAsync(o => o.Id == id);
            return order is null ? null : ToDetailDto(order);
        }

        // Short overload (Polymorphism): default to no note, no acting admin.
        public Task<OrderDetailDto?> UpdateOrderStatusAsync(string displayId, string newStatus) =>
            UpdateOrderStatusAsync(displayId, newStatus, null, null);

        public async Task<OrderDetailDto?> UpdateOrderStatusAsync(string displayId, string newStatus, string? note, int? changedByAdminId)
        {
            if (!TryParseDisplayId(displayId, out var id)) return null;

            var status = (newStatus ?? string.Empty).Trim().ToLowerInvariant();
            if (!ValidStatuses.Contains(status))
                throw new ArgumentException($"'{newStatus}' is not a valid order status.");

            var order = await Query().FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return null;

            order.Status = status;
            order.UpdatedAt = DateTime.UtcNow;

            Context.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = order.Id,
                Status = status,
                Note = note,
                ChangedByAdminId = changedByAdminId,
                CreatedAt = DateTime.UtcNow,
            });

            await Context.SaveChangesAsync();

            // Re-fetch with fresh includes so the returned DTO reflects the new history row.
            var refreshed = await Query().FirstAsync(o => o.Id == id);
            return ToDetailDto(refreshed);
        }

        // ---------------------------------------------------------------
        //  Private mapping / formatting helpers (Encapsulation)
        // ---------------------------------------------------------------

        private static bool TryParseDisplayId(string displayId, out int id)
        {
            id = 0;
            if (string.IsNullOrWhiteSpace(displayId)) return false;
            var raw = displayId.Trim();
            if (raw.StartsWith(DisplayPrefix, StringComparison.OrdinalIgnoreCase))
                raw = raw.Substring(DisplayPrefix.Length);
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out id);
        }

        private static string ToDisplayId(int id) => $"{DisplayPrefix}{id:D5}";

        private static string TitleCase(string value) =>
            CultureInfo.InvariantCulture.TextInfo.ToTitleCase(value.Replace('_', ' '));

        private static string FormatDate(DateTime dt) =>
            dt.ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);

        private sealed class AddressSnapshot
        {
            public string? FullName { get; set; }
            public string? Phone { get; set; }
            public string? AddressLine1 { get; set; }
            public string? AddressLine2 { get; set; }
            public string? City { get; set; }
            public string? State { get; set; }
            public string? PostalCode { get; set; }
            public string? Country { get; set; }
        }

        private static AddressSnapshot ParseAddress(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<AddressSnapshot>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new AddressSnapshot();
            }
            catch
            {
                return new AddressSnapshot();
            }
        }

        private static string FirstItemImage(Order order)
        {
            var first = order.OrderItems.FirstOrDefault();
            return first?.ProductImageSnapshot ?? "/placeholder-product.png";
        }

        private OrderListItemDto ToListItemDto(Order order)
        {
            var address = ParseAddress(order.ShippingAddress);
            return new OrderListItemDto
            {
                Id = ToDisplayId(order.Id),
                Customer = $"{order.User.FirstName} {order.User.LastName}",
                Email = order.User.Email,
                Total = order.TotalAmount,
                Items = order.OrderItems.Sum(oi => oi.Quantity),
                Status = TitleCase(order.Status),
                Payment = TitleCase(order.PaymentMethod),
                Date = FormatDate(order.CreatedAt),
                Img = FirstItemImage(order),
                Address = $"{address.AddressLine1}, {address.City}, {address.State}",
            };
        }

        private OrderDetailDto ToDetailDto(Order order)
        {
            var address = ParseAddress(order.ShippingAddress);

            var items = order.OrderItems.Select(oi => new OrderItemDetailDto
            {
                Id = oi.Id,
                ProductId = oi.ProductId,
                Name = oi.ProductNameSnapshot,
                Brand = oi.Product?.Brand?.Name,
                Price = oi.UnitPrice,
                Qty = oi.Quantity,
                Image = oi.ProductImageSnapshot ?? "/placeholder-product.png",
                Sku = oi.ProductSkuSnapshot ?? "N/A",
            }).ToList();

            return new OrderDetailDto
            {
                Id = ToDisplayId(order.Id),
                Customer = $"{order.User.FirstName} {order.User.LastName}",
                Email = order.User.Email,
                Phone = order.User.Phone ?? address.Phone ?? "N/A",
                Total = order.TotalAmount,
                Subtotal = order.Subtotal,
                Shipping = order.ShippingFee,
                Tax = order.TaxAmount,
                Discount = order.DiscountAmount + order.CouponDiscount,
                Status = TitleCase(order.Status),
                Payment = TitleCase(order.PaymentMethod),
                PaymentStatus = TitleCase(order.PaymentStatus),
                Date = FormatDate(order.CreatedAt),
                CustomerNote = order.CustomerNote,
                Address = new OrderAddressDto
                {
                    Line1 = address.AddressLine1 ?? "",
                    Line2 = address.AddressLine2,
                    City = address.City ?? "",
                    State = address.State ?? "",
                    Zip = address.PostalCode ?? "",
                    Country = address.Country ?? "",
                },
                Items = items,
                Timeline = BuildTimeline(order),
            };
        }

        private List<OrderTimelineStepDto> BuildTimeline(Order order)
        {
            // Fixed display steps, same shape the frontend mock used.
            var steps = new[] { "pending", "confirmed", "processing", "shipped", "delivered" };
            var stepLabels = new Dictionary<string, string>
            {
                ["pending"] = "Order Placed",
                ["confirmed"] = "Confirmed by Admin",
                ["processing"] = "Processing",
                ["shipped"] = "Shipped",
                ["delivered"] = "Delivered",
            };

            var historyByStatus = order.OrderStatusHistories
                .GroupBy(h => h.Status)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(h => h.CreatedAt).First());

            var currentIndex = Array.IndexOf(steps, order.Status);
            var result = new List<OrderTimelineStepDto>();

            for (int i = 0; i < steps.Length; i++)
            {
                var stepKey = steps[i];
                var done = order.Status == "cancelled" ? i == 0 : i <= currentIndex;
                string time;
                if (stepKey == "pending")
                {
                    time = FormatDate(order.CreatedAt);
                }
                else if (historyByStatus.TryGetValue(stepKey, out var hist))
                {
                    time = FormatDate(hist.CreatedAt);
                }
                else
                {
                    time = "Pending";
                }
                result.Add(new OrderTimelineStepDto { Status = stepLabels[stepKey], Time = time, Done = done });
            }

            if (order.Status == "cancelled")
            {
                result.Add(new OrderTimelineStepDto
                {
                    Status = "Cancelled",
                    Time = historyByStatus.TryGetValue("cancelled", out var c) ? FormatDate(c.CreatedAt) : FormatDate(order.UpdatedAt),
                    Done = true,
                });
            }

            return result;
        }
    }
}
