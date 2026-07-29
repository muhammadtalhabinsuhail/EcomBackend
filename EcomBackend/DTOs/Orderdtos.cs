// =============================================================================
//  Dtos/OrderDtos.cs
//  NEW FILE — Order-related DTOs for the Admin Orders feature.
//  Kept separate from entity models on purpose (Abstraction pillar):
//  the API never leaks EF entities or DB-internal shapes to the client.
// =============================================================================
using System;
using System.Collections.Generic;

namespace EcomBackend.Dtos
{
    // ---- Shared paged wrapper (reused for any admin list endpoint) --------
    public class PagedResultDto<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
    }

    // ---- Row shown in the Orders table ------------------------------------
    public class OrderListItemDto
    {
        public string Id { get; set; } = null!;          // formatted "SZ-00312"
        public string Customer { get; set; } = null!;
        public string Email { get; set; } = null!;
        public decimal Total { get; set; }
        public int Items { get; set; }
        public string Status { get; set; } = null!;       // Title-cased for UI: Pending/Confirmed/...
        public string Payment { get; set; } = null!;       // Title-cased payment method label
        public string Date { get; set; } = null!;          // pre-formatted display date
        public string Img { get; set; } = null!;           // first item's image (snapshot or product image)
        public string Address { get; set; } = null!;       // short "line1, city, state"
    }

    // ---- Address block on the detail page ----------------------------------
    public class OrderAddressDto
    {
        public string Line1 { get; set; } = null!;
        public string? Line2 { get; set; }
        public string City { get; set; } = null!;
        public string State { get; set; } = null!;
        public string Zip { get; set; } = null!;
        public string Country { get; set; } = null!;
    }

    // ---- One line item on the detail page ----------------------------------
    public class OrderItemDetailDto
    {
        public int Id { get; set; }
        public int? ProductId { get; set; }
        public string Name { get; set; } = null!;
        public string? Brand { get; set; }
        public decimal Price { get; set; }
        public int Qty { get; set; }
        public string Image { get; set; } = null!;
        public string Sku { get; set; } = null!;
    }

    // ---- One step in the order timeline -------------------------------------
    public class OrderTimelineStepDto
    {
        public string Status { get; set; } = null!;
        public string Time { get; set; } = null!;   // "Pending" or formatted date
        public bool Done { get; set; }
    }

    // ---- Full order detail payload -------------------------------------------
    public class OrderDetailDto
    {
        public string Id { get; set; } = null!;
        public string Customer { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Phone { get; set; } = null!;
        public decimal Total { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Shipping { get; set; }
        public decimal Tax { get; set; }
        public decimal Discount { get; set; }
        public string Status { get; set; } = null!;
        public string Payment { get; set; } = null!;
        public string PaymentStatus { get; set; } = null!;
        public string Date { get; set; } = null!;
        public string? CustomerNote { get; set; }
        public OrderAddressDto Address { get; set; } = null!;
        public List<OrderItemDetailDto> Items { get; set; } = new();
        public List<OrderTimelineStepDto> Timeline { get; set; } = new();
    }

    // ---- Incoming request: admin changes an order's status --------------------
    public class UpdateOrderStatusRequestDto
    {
        // Accepts values matching chk_orders_status:
        // pending | confirmed | processing | shipped | delivered | cancelled
        public string Status { get; set; } = null!;
        public string? Note { get; set; }
    }

    // ---- Query params for GET /api/admin/orders --------------------------------
    public class OrderQueryDto
    {
        public string? Search { get; set; }
        public string? Status { get; set; }   // "All" or one of the order statuses
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 8;
    }
}
