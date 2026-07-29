using System;
using System.Collections.Generic;

namespace EcomBackend.DTOs
{
    // ================================================================
    //  CUSTOMER DTOs
    //
    //  OOP NOTE — Inheritance:
    //  CustomerBaseDto holds every field that BOTH the customer list page
    //  (Customers.tsx) and the customer detail page (CustomerDetail.tsx)
    //  need. CustomerListItemDto and CustomerDetailDto each inherit it and
    //  only add what is unique to their screen, instead of repeating the
    //  same eight properties twice.
    //
    //  OOP NOTE — Encapsulation:
    //  Every property below has a private-style auto-implemented setter
    //  exposed only through the public property — callers (the controller,
    //  System.Text.Json) can read/write through the property only, never
    //  reach into hidden state. The class is the single source of truth for
    //  what a "customer" looks like on the wire.
    // ================================================================

    public abstract class CustomerBaseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? Phone { get; set; }
        public string? AvatarUrl { get; set; }

        // Mapped from users.status (active/inactive/banned) → "Active"/"Inactive"/"Banned".
        // NOTE: the mock UI also had a "New" status/filter that does not exist as a
        // value in the users.status CHECK constraint, so it is intentionally dropped
        // here per the "skip anything not backed by the database" instruction.
        public string Status { get; set; } = null!;

        // Formatted users.created_at, e.g. "Jan 15, 2024"
        public string Joined { get; set; } = null!;

        public int Orders { get; set; }
        public decimal Spent { get; set; }

        // Computed against customer_tier_config (Silver/Gold/Platinum), null if no tier matches.
        public string? Tier { get; set; }
    }

    /// <summary>Row shape for GET /api/admin/customers (Customers.tsx table).</summary>
    public class CustomerListItemDto : CustomerBaseDto
    {
    }

    /// <summary>Full shape for GET /api/admin/customers/{id} (CustomerDetail.tsx).</summary>
    public class CustomerDetailDto : CustomerBaseDto
    {
        // Built from the default user_addresses row (is_default = true), or null if the
        // customer never saved one.
        public string? Address { get; set; }

        public int Wishlist { get; set; }
        public int Reviews { get; set; }

        public List<RecentOrderDto> RecentOrders { get; set; } = new();
    }

    /// <summary>One row inside CustomerDetailDto.RecentOrders — mirrors orders + order_items.</summary>
    public class RecentOrderDto
    {
        public string Id { get; set; } = null!;      // formatted order code, e.g. "SZ-00312"
        public string Date { get; set; } = null!;     // formatted orders.created_at
        public string Status { get; set; } = null!;   // orders.status, capitalized
        public decimal Total { get; set; }            // orders.total_amount
        public int Items { get; set; }                // sum of order_items.quantity
    }

    /// <summary>
    /// Dedicated paging wrapper for the customers endpoint. Kept separate from any
    /// existing PagedResult&lt;T&gt; used by Products/Orders on purpose, so this file
    /// never collides with — or silently mismatches the property names of — a type
    /// that already exists elsewhere in the project.
    /// </summary>
    public class CustomerPagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
    }
}