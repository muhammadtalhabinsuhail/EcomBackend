using EcomBackend.Interfaces;
using EcomBackend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EcomBackend.Controllers;

/// <summary>Powers the category grid on Home.tsx and the Category.tsx header.</summary>
[Route("api/[controller]")]
public class CategoriesController : BaseApiController
{
    private readonly ICategory_Service _categoryService;
    private readonly ILogger<CategoriesController> _logger;

    public CategoriesController(ICategory_Service categoryService, ILogger<CategoriesController> logger)
    {
        _categoryService = categoryService;
        _logger = logger;
    }

    /// <summary>GET /api/categories</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            var categories = await _categoryService.GetAllActiveAsync();
            return Success(categories);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch categories");
            return ServerErrorResponse("Something went wrong while loading categories.");
        }
    }

    /// <summary>GET /api/categories/electronics — used for the Category.tsx hero banner.</summary>
    [HttpGet("{slug}")]
    public async Task<IActionResult> GetBySlug(string slug)
    {
        try
        {
            var category = await _categoryService.GetBySlugAsync(slug);
            return category is null
                ? NotFoundResponse("This category does not exist.")
                : Success(category);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch category {Slug}", slug);
            return ServerErrorResponse("Something went wrong while loading this category.");
        }
    }
}
