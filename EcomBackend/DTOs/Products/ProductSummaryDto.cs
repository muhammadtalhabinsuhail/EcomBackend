namespace EcomBackend.DTOs.Products;

/// <summary>
/// Card-level product data — exactly what ProductCard.tsx renders on
/// Home / Products / Category / Search. Kept deliberately small so list
/// endpoints stay light.
///
/// This is the BASE class of the product DTO hierarchy (INHERITANCE):
/// ProductDetailDto extends this with the extra fields only the single
/// product page needs, instead of duplicating every property twice.
/// </summary>
public class ProductSummaryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public decimal Price { get; set; }
    public decimal? OriginalPrice { get; set; }
    public int Discount { get; set; }
    public decimal Rating { get; set; }
    public int ReviewCount { get; set; }
    public string Image { get; set; } = null!;
    public string? Brand { get; set; }
    public string Category { get; set; } = null!;
    public string? Badge { get; set; }
    public bool InStock { get; set; }
}
