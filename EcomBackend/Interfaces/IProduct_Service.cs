using EcomBackend.DTOs.Common;
using EcomBackend.DTOs.Products;

namespace EcomBackend.Services.Interfaces;

/// <summary>
/// Abstraction (ABSTRACTION pillar) that ProductsController and HomeController
/// depend on. Neither controller knows or cares whether products come from
/// EF Core, a cache, or a mock — only this contract matters.
/// </summary>
public interface IProduct_Service
{
    Task<PagedResult<ProductSummaryDto>> GetProductsAsync(ProductQueryParams query);

    Task<ProductDetailDto?> GetProductByIdAsync(int id);

    /// <summary>Overload — same intent (find one product), different key.
    /// (POLYMORPHISM via method overloading.)</summary>
    Task<ProductDetailDto?> GetProductBySlugAsync(string slug);

    Task<List<ProductSummaryDto>> GetFeaturedAsync(int count);

    Task<List<ProductSummaryDto>> GetByBadgeAsync(string badge, int count);

    Task<List<ProductSummaryDto>> GetNewArrivalsAsync(int count);

    Task<List<ProductSummaryDto>> GetRelatedAsync(int productId, int count);

    Task<List<string>> GetActiveBrandNamesAsync(int count);
}
