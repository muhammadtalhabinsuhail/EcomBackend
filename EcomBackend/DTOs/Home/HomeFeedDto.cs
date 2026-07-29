using EcomBackend.DTOs;
using EcomBackend.DTOs.Products;

namespace EcomBackend.DTOs.Home;

/// <summary>
/// Single aggregate payload for the Home page — one round trip instead of
/// six, since Home.tsx renders six independent sections.
/// </summary>
public class HomeFeedDto
{
    public List<HeroSlideDto> HeroSlides { get; set; } = new();
    public List<CategoryDto> Categories { get; set; } = new();
    public List<ProductSummaryDto> FeaturedProducts { get; set; } = new();
    public List<ProductSummaryDto> BestSellers { get; set; } = new();
    public List<ProductSummaryDto> NewArrivals { get; set; } = new();
    public List<ProductSummaryDto> FlashSale { get; set; } = new();
    public List<string> Brands { get; set; } = new();
    public List<TestimonialDto> Testimonials { get; set; } = new();
}
