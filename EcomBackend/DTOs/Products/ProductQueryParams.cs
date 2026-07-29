namespace EcomBackend.DTOs.Products;

/// <summary>
/// Everything the Products / Category / Search pages can filter or sort by.
/// Bound automatically from the query string, e.g.
///   GET /api/products?category=electronics&brand=Sony&sort=price-asc&page=1
/// </summary>
public class ProductQueryParams
{
    public string? Search { get; set; }
    public string? CategorySlug { get; set; }
    public List<string>? Brands { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public decimal? MinRating { get; set; }
    public bool? InStockOnly { get; set; }
    public string? Badge { get; set; }

    // "latest" | "popular" | "price-asc" | "price-desc" | "rating"
    public string Sort { get; set; } = "latest";

    private int _page = 1;
    public int Page { get => _page; set => _page = value < 1 ? 1 : value; }

    private int _pageSize = 12;
    public int PageSize { get => _pageSize; set => _pageSize = value is < 1 or > 100 ? 12 : value; }
}
