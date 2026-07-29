using EcomBackend.DTOs.Products;
using EcomBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace EcomBackend.Services.Base;

/// <summary>
/// Abstract base class shared by every service that needs to turn a
/// <see cref="Product"/> entity into a <see cref="ProductSummaryDto"/>
/// (ProductService, and later a SearchService / RecommendationService, etc.)
///
/// INHERITANCE: concrete services extend this instead of re-writing the same
/// EF query + mapping code.
/// POLYMORPHISM: <see cref="MapToSummary"/> is virtual — a subclass can
/// override it (e.g. to inject a "recently viewed" flag) without touching
/// the base query logic.
/// ENCAPSULATION: the DbContext and mapping details are protected/private —
/// callers of the derived services only ever see DTOs, never EF entities.
/// </summary>
public abstract class ProductQueryServiceBase
{
    protected readonly AppDbContext Db;

    protected ProductQueryServiceBase(AppDbContext db)
    {
        Db = db;
    }

    /// <summary>Base queryable: active products only, with the lookups every
    /// list/detail view needs. Kept as IQueryable so subclasses can keep
    /// composing .Where()/.OrderBy() before the query ever hits the DB.</summary>
    protected IQueryable<Product> ActiveProductsQuery()
    {
        return Db.Products
            .Where(p => p.Status == "active")
            .Include(p => p.Brand)
            .Include(p => p.Category)
            .Include(p => p.Inventory)
            .AsNoTracking();
    }

    /// <summary>Maps one entity to the card-level DTO. Virtual so it can be
    /// customised by a derived service (POLYMORPHISM).</summary>
    protected virtual ProductSummaryDto MapToSummary(Product p, string? primaryImageUrl)
    {
        return new ProductSummaryDto
        {
            Id = p.Id,
            Name = p.Name,
            Slug = p.Slug,
            Price = p.Price,
            OriginalPrice = p.OriginalPrice,
            Discount = p.DiscountPct ?? 0,
            Rating = p.Rating,
            ReviewCount = p.ReviewCount,
            Image = primaryImageUrl ?? "https://placehold.co/400x400?text=No+Image",
            Brand = p.Brand?.Name,
            Category = p.Category.Name,
            Badge = p.Badge,
            InStock = (p.Inventory?.Quantity ?? 0) > 0,
        };
    }

    /// <summary>Batch-loads the primary (sort_order = 0 / is_primary) image
    /// for a set of product ids in a single query, avoiding N+1 selects.</summary>
    protected async Task<Dictionary<int, string>> GetPrimaryImagesAsync(IEnumerable<int> productIds)
    {
        var ids = productIds.ToList();

        var images = await Db.ProductImages
            .Where(pi => ids.Contains(pi.ProductId))
            .OrderBy(pi => pi.IsPrimary ? 0 : 1)
            .ThenBy(pi => pi.SortOrder)
            .AsNoTracking()
            .ToListAsync();

        return images
            .GroupBy(pi => pi.ProductId)
            .ToDictionary(g => g.Key, g => g.First().ImageUrl);
    }

    protected IQueryable<Product> ApplySort(IQueryable<Product> query, string sort)
    {
        return sort switch
        {
            "price-asc" => query.OrderBy(p => p.Price),
            "price-desc" => query.OrderByDescending(p => p.Price),
            "rating" => query.OrderByDescending(p => p.Rating),
            "popular" => query.OrderByDescending(p => p.ReviewCount),
            _ => query.OrderByDescending(p => p.CreatedAt), // "latest" default
        };
    }

   
}
