namespace EcomBackend.DTOs.Products;

/// <summary>
/// Single-product-page payload. INHERITS every field from ProductSummaryDto
/// (id, name, price, rating...) and adds the extras ProductDetail.tsx needs.
/// Demonstrates inheritance: this "is a" ProductSummaryDto plus more detail,
/// so any code that accepts a ProductSummaryDto can also accept this
/// (polymorphism) without changes.
/// </summary>
public class ProductDetailDto : ProductSummaryDto
{
    public string Sku { get; set; } = null!;
    public string? Description { get; set; }
    public int StockCount { get; set; }
    public string CategorySlug { get; set; } = null!;
    public List<string> Images { get; set; } = new();
    public List<SpecificationDto> Specifications { get; set; } = new();
    public List<ReviewDto> Reviews { get; set; } = new();
}
