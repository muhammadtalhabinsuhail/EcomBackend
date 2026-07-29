using EcomBackend.DTOs.Home;
using EcomBackend.Models;
using EcomBackend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcomBackend.Services;

/// <summary>
/// Orchestrates the Home page feed by composing the other services
/// (IProductService, ICategoryService) rather than querying the DbContext
/// itself. This is composition-based reuse — HomeService "has a"
/// IProductService instead of re-implementing product logic, which keeps
/// each service focused on a single responsibility.
/// </summary>
public class HomeService : IHomeService
{
    private readonly AppDbContext _db;
    private readonly IProduct_Service _productService;
    private readonly ICategory_Service _categoryService;

    public HomeService(AppDbContext db, IProduct_Service productService, ICategory_Service categoryService)
    {
        _db = db;
        _productService = productService;
        _categoryService = categoryService;
    }

    public async Task<HomeFeedDto> GetHomeFeedAsync()
    {
        var heroSlides = await _db.HeroSlides
            .Where(h => h.IsActive)
            .OrderBy(h => h.SortOrder)
            .Select(h => new HeroSlideDto
            {
                Id = h.Id,
                Title = h.Title,
                Subtitle = h.Subtitle,
                Badge = h.Badge,
                CtaText = h.CtaText,
                CtaLink = h.CtaLink,
                BgClasses = h.BgClasses,
            })
            .AsNoTracking()
            .ToListAsync();

        var categories = await _categoryService.GetAllActiveAsync();
        var featured = await _productService.GetFeaturedAsync(8);
        var bestSellers = await _productService.GetByBadgeAsync("best_seller", 6);
        var newArrivals = await _productService.GetNewArrivalsAsync(6);
        var flashSale = await _productService.GetByBadgeAsync("sale", 4);
        var brands = await _productService.GetActiveBrandNamesAsync(12);
        var testimonials = await GetTestimonialsAsync(4);

        return new HomeFeedDto
        {
            HeroSlides = heroSlides,
            Categories = categories,
            FeaturedProducts = featured,
            BestSellers = bestSellers,
            NewArrivals = newArrivals,
            FlashSale = flashSale,
            Brands = brands,
            Testimonials = testimonials,
        };
    }

    private async Task<List<TestimonialDto>> GetTestimonialsAsync(int count)
    {
        var reviews = await _db.Reviews
            .Where(r => r.Status == "published" && r.IsVerified && r.Rating >= 4)
            .Include(r => r.User)
            .OrderByDescending(r => r.HelpfulCount)
            .Take(count)
            .AsNoTracking()
            .ToListAsync();

        return reviews.Select(r => new TestimonialDto
        {
            Id = r.Id,
            Name = $"{r.User.FirstName} {(r.User.LastName.Length > 0 ? r.User.LastName[..1] : "")}.",
            Rating = r.Rating,
            Text = r.Comment,
            Date = r.CreatedAt.ToString("MMM d, yyyy"),
            Verified = r.IsVerified,
        }).ToList();
    }
}
