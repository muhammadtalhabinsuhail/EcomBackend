using EcomBackend.DTOs.Products;
using EcomBackend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EcomBackend.Controllers;

/// <summary>
/// Powers Products.tsx, Category.tsx, Search.tsx and ProductDetail.tsx.
/// Depends only on IProductService (ABSTRACTION) — swapping the
/// implementation later (e.g. adding caching) never touches this file.
/// </summary>
[Route("api/[controller]")]
public class ProductsController : BaseApiController
{
    private readonly IProduct_Service _productService;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(IProduct_Service productService, ILogger<ProductsController> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    /// <summary>
    /// GET /api/products?search=&category=&brand=Sony&brand=Apple&minPrice=&maxPrice=
    ///                    &minRating=&inStockOnly=&badge=&sort=latest&page=1&pageSize=12
    /// Backs Products.tsx, Category.tsx (via category=) and Search.tsx (via search=).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetProducts(
        [FromQuery] string? search,
        [FromQuery] string? category,
        [FromQuery(Name = "brand")] List<string>? brands,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] decimal? minRating,
        [FromQuery] bool? inStockOnly,
        [FromQuery] string? badge,
        [FromQuery] string sort = "latest",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12)
    {
        try
        {
            var query = new ProductQueryParams
            {
                Search = search,
                CategorySlug = category,
                Brands = brands,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                MinRating = minRating,
                InStockOnly = inStockOnly,
                Badge = badge,
                Sort = sort,
                Page = page,
                PageSize = pageSize,
            };

            var result = await _productService.GetProductsAsync(query);
            return Success(result, "Products fetched successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch products");
            return ServerErrorResponse("Something went wrong while loading products. Please try again.");
        }
    }

    /// <summary>GET /api/products/5 — used by ProductDetail.tsx.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var product = await _productService.GetProductByIdAsync(id);
            return product is null
                ? NotFoundResponse("This product could not be found. It may have been removed.")
                : Success(product);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch product {ProductId}", id);
            return ServerErrorResponse("Something went wrong while loading this product.");
        }
    }

    /// <summary>GET /api/products/slug/sony-wh-1000xm5 — friendly-URL alternative.</summary>
    [HttpGet("slug/{slug}")]
    public async Task<IActionResult> GetBySlug(string slug)
    {
        try
        {
            var product = await _productService.GetProductBySlugAsync(slug);
            return product is null
                ? NotFoundResponse("This product could not be found. It may have been removed.")
                : Success(product);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch product by slug {Slug}", slug);
            return ServerErrorResponse("Something went wrong while loading this product.");
        }
    }

    /// <summary>GET /api/products/5/related?count=4</summary>
    [HttpGet("{id:int}/related")]
    public async Task<IActionResult> GetRelated(int id, [FromQuery] int count = 4)
    {
        try
        {
            var related = await _productService.GetRelatedAsync(id, count);
            return Success(related);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch related products for {ProductId}", id);
            return ServerErrorResponse("Something went wrong while loading related products.");
        }
    }

    /// <summary>GET /api/products/brands — used to populate the brand filter list.</summary>
    [HttpGet("brands")]
    public async Task<IActionResult> GetBrands([FromQuery] int count = 24)
    {
        try
        {
            var brands = await _productService.GetActiveBrandNamesAsync(count);
            return Success(brands);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch brand list");
            return ServerErrorResponse("Something went wrong while loading brands.");
        }
    }
}
