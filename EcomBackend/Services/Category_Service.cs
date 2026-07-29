using EcomBackend.DTOs;
using EcomBackend.Models;
using EcomBackend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcomBackend.Services;

/// <summary>
/// Implements ICategoryService (ABSTRACTION). Encapsulates all EF Core
/// details for categories — controllers never see the Category entity.
/// </summary>
public class Category_Service : ICategory_Service
{
    private readonly AppDbContext _db;

    public Category_Service(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<CategoryDto>> GetAllActiveAsync()
    {
        return await _db.Categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Slug = c.Slug,
                Icon = c.Icon,
                Color = c.Color,
                ProductCount = c.Products.Count(p => p.Status == "active"),
            })
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<CategoryDto?> GetBySlugAsync(string slug)
    {
        return await _db.Categories
            .Where(c => c.Slug == slug && c.IsActive)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Slug = c.Slug,
                Icon = c.Icon,
                Color = c.Color,
                ProductCount = c.Products.Count(p => p.Status == "active"),
            })
            .AsNoTracking()
            .FirstOrDefaultAsync();
    }
}
