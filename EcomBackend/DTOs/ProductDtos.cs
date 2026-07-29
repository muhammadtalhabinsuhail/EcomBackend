//using Microsoft.AspNetCore.Http;

//namespace EcomBackend.DTOs
//{
//    // ---------- Full product shape used by Products list + Edit page ----------
//    public class ProductDto
//    {
//        public int Id { get; set; }
//        public string Name { get; set; } = null!;
//        public string Slug { get; set; } = null!;
//        public string Sku { get; set; } = null!;
//        public string? Description { get; set; }
//        public decimal Price { get; set; }
//        public decimal? OriginalPrice { get; set; }
//        public short? DiscountPct { get; set; }
//        public string? Badge { get; set; }
//        public decimal Rating { get; set; }
//        public int ReviewCount { get; set; }
//        public string Status { get; set; } = null!;

//        public int CategoryId { get; set; }
//        public string CategoryName { get; set; } = null!;

//        public int? BrandId { get; set; }
//        public string? BrandName { get; set; }

//        public int Stock { get; set; }
//        public int LowStockThreshold { get; set; }

//        public string? ImageUrl { get; set; }

//        public DateTime CreatedAt { get; set; }
//        public DateTime UpdatedAt { get; set; }
//    }

//    // Lightweight row for the Products table (keeps payload small on list pages)
//    public class ProductListItemDto
//    {
//        public int Id { get; set; }
//        public string Name { get; set; } = null!;
//        public string Sku { get; set; } = null!;
//        public string? BrandName { get; set; }
//        public string CategoryName { get; set; } = null!;
//        public decimal Price { get; set; }
//        public decimal? OriginalPrice { get; set; }
//        public short? DiscountPct { get; set; }
//        public int Stock { get; set; }
//        public decimal Rating { get; set; }
//        public string? Badge { get; set; }
//        public string Status { get; set; } = null!;
//        public string? ImageUrl { get; set; }
//    }

//    public class PagedResult<T>
//    {
//        public List<T> Items { get; set; } = new();
//        public int TotalCount { get; set; }
//        public int Page { get; set; }
//        public int PageSize { get; set; }
//        public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
//    }

//    // ---------- POST api/admin/products (multipart/form-data) ----------
//    public class CreateProductDto
//    {
//        public string Name { get; set; } = null!;
//        public int CategoryId { get; set; }
//        public int? BrandId { get; set; }
//        public string? Sku { get; set; }
//        public string? Description { get; set; }
//        public decimal Price { get; set; }
//        public decimal? OriginalPrice { get; set; }
//        public int Stock { get; set; }
//        public string? Badge { get; set; }
//        public string? Status { get; set; } = "active";
//        public IFormFile? ImageFile { get; set; }
//        public string? ImageUrl { get; set; }
//    }

//    // ---------- PUT api/admin/products/{id} (multipart/form-data) ----------
//    public class UpdateProductDto
//    {
//        public string Name { get; set; } = null!;
//        public int CategoryId { get; set; }
//        public int? BrandId { get; set; }
//        public string? Sku { get; set; }
//        public string? Description { get; set; }
//        public decimal Price { get; set; }
//        public decimal? OriginalPrice { get; set; }
//        public int Stock { get; set; }
//        public string? Badge { get; set; }
//        public string? Status { get; set; } = "active";
//        public IFormFile? ImageFile { get; set; }
//        public string? ImageUrl { get; set; }
//    }

//    public class UpdateStockDto
//    {
//        public int Stock { get; set; }
//        public string? Note { get; set; }
//    }

//    public class BrandDto
//    {
//        public int Id { get; set; }
//        public string Name { get; set; } = null!;
//    }

//    /// <summary>
//    /// Mirrors the Postgres CHECK constraint "chk_products_badge" exactly.
//    /// Keep this in sync if that constraint ever changes.
//    /// </summary>
//    public static class ProductBadges
//    {
//        public static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
//        {
//            "new", "hot", "sale", "best_seller", "trending", "limited", "top_seller", "best_value", "just_in"
//        };

//        public static bool IsValid(string? badge) => string.IsNullOrWhiteSpace(badge) || Allowed.Contains(badge);
//    }
//}


using Microsoft.AspNetCore.Http;

namespace EcomBackend.DTOs
{
    // ---------- Full product shape used by Products list + Edit page ----------
    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Slug { get; set; } = null!;
        public string Sku { get; set; } = null!;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public decimal? OriginalPrice { get; set; }
        public short? DiscountPct { get; set; }
        public string? Badge { get; set; }
        public decimal Rating { get; set; }
        public int ReviewCount { get; set; }
        public string Status { get; set; } = null!;

        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = null!;

        public int? BrandId { get; set; }
        public string? BrandName { get; set; }

        public int Stock { get; set; }
        public int LowStockThreshold { get; set; }

        public string? ImageUrl { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    // Lightweight row for the Products table (keeps payload small on list pages)
    public class ProductListItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Sku { get; set; } = null!;
        public string? BrandName { get; set; }
        public string CategoryName { get; set; } = null!;
        public decimal Price { get; set; }
        public decimal? OriginalPrice { get; set; }
        public short? DiscountPct { get; set; }
        public int Stock { get; set; }
        public decimal Rating { get; set; }
        public string? Badge { get; set; }
        public string Status { get; set; } = null!;
        public string? ImageUrl { get; set; }
    }

    public class AdminPagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    }

    // ---------- POST api/admin/products (multipart/form-data) ----------
    public class CreateProductDto
    {
        public string Name { get; set; } = null!;
        public int CategoryId { get; set; }
        public int? BrandId { get; set; }
        public string? Sku { get; set; }
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public decimal? OriginalPrice { get; set; }
        public int Stock { get; set; }
        public string? Badge { get; set; }
        public string? Status { get; set; } = "active";
        public IFormFile? ImageFile { get; set; }
        public string? ImageUrl { get; set; }
    }

    // ---------- PUT api/admin/products/{id} (multipart/form-data) ----------
    public class UpdateProductDto
    {
        public string Name { get; set; } = null!;
        public int CategoryId { get; set; }
        public int? BrandId { get; set; }
        public string? Sku { get; set; }
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public decimal? OriginalPrice { get; set; }
        public int Stock { get; set; }
        public string? Badge { get; set; }
        public string? Status { get; set; } = "active";
        public IFormFile? ImageFile { get; set; }
        public string? ImageUrl { get; set; }
    }

    public class UpdateStockDto
    {
        public int Stock { get; set; }
        public string? Note { get; set; }
    }

    // ---------- GET api/admin/inventory (row per product for the Inventory page) ----------
    public class InventoryItemDto
    {
        public int Id { get; set; }              // ProductId — the Inventory page keys off the product
        public string Name { get; set; } = null!;
        public string Sku { get; set; } = null!;
        public string? ImageUrl { get; set; }
        public string? BrandName { get; set; }
        public string CategoryName { get; set; } = null!;
        public int Stock { get; set; }
        public int MinStock { get; set; }         // = LowStockThreshold
    }

    // ---------- GET api/admin/inventory/{productId}/history ----------
    public class InventoryLogDto
    {
        public int Id { get; set; }
        public string ChangeType { get; set; } = null!;   // increase | decrease | update | initial | order_deduct | order_cancel_restore
        public int QuantityBefore { get; set; }
        public int QuantityDelta { get; set; }
        public int QuantityAfter { get; set; }
        public string? Note { get; set; }
        public string? AdminName { get; set; }            // null = system-generated
        public DateTime CreatedAt { get; set; }
    }

    public class BrandDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
    }

    /// <summary>
    /// Mirrors the Postgres CHECK constraint "chk_products_badge" exactly.
    /// Keep this in sync if that constraint ever changes.
    /// </summary>
    public static class ProductBadges
    {
        public static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
        {
            "new", "hot", "sale", "best_seller", "trending", "limited", "top_seller", "best_value", "just_in"
        };

        public static bool IsValid(string? badge) => string.IsNullOrWhiteSpace(badge) || Allowed.Contains(badge);
    }

    /// <summary>
    /// Mirrors the Postgres CHECK constraint "chk_inventory_logs_change_type" exactly.
    /// </summary>
    public static class InventoryChangeTypes
    {
        public const string Initial = "initial";
        public const string Increase = "increase";
        public const string Decrease = "decrease";
        public const string Update = "update";
        public const string OrderDeduct = "order_deduct";
        public const string OrderCancelRestore = "order_cancel_restore";

        public static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
        {
            Initial, Increase, Decrease, Update, OrderDeduct, OrderCancelRestore
        };

        // Admin-panel stock edits are always either up or down — never a bare "update".
        public static string ForDelta(int delta) => delta >= 0 ? Increase : Decrease;
    }
}