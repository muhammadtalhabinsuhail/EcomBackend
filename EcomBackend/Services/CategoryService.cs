using EcomBackend.DTOs;
using EcomBackend.Interfaces;
using EcomBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace EcomBackend.Services
{
    /// <summary>
    /// INHERITANCE: reuses GenerateSlug()/GenerateSku() from BaseService.
    /// ABSTRACTION: consumed by the controller purely through ICategoryService.
    /// ENCAPSULATION: _context and _cloudinary are private to the base/this class.
    /// POLYMORPHISM: DeleteAsync overrides BaseService's abstract method with
    /// category-specific business rules (can't delete if it has children or products).
    /// </summary>
    public class CategoryService : BaseService, ICategoryService
    {
        private readonly ICloudinaryService _cloudinaryService;

        public CategoryService(AppDbContext context, ICloudinaryService cloudinaryService) : base(context)
        {
            _cloudinaryService = cloudinaryService;
        }

        public async Task<List<CategoryDto>> GetAllAsync()
        {
            return await _context.Categories
                .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
                .Select(c => MapToDto(c, c.Products.Count))
                .ToListAsync();
        }

        public async Task<CategoryDto?> GetByIdAsync(int id)
        {
            var category = await _context.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id);
            return category == null ? null : MapToDto(category, category.Products.Count);
        }

        public async Task<CategoryDto> CreateAsync(CreateCategoryDto dto)
        {
            var baseSlug = GenerateSlug(dto.Name);
            var slug = await EnsureUniqueSlugAsync(baseSlug);

            string? iconUrl = dto.Icon;
            if (dto.IconFile != null)
                iconUrl = await _cloudinaryService.UploadImageAsync(dto.IconFile, "categories/icons");

            var category = new Category
            {
                Name = dto.Name.Trim(),
                Slug = slug,
                ParentId = dto.ParentId,
                Icon = iconUrl,
                Color = dto.Color,
                SortOrder = dto.SortOrder,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            return MapToDto(category, 0);
        }

        public async Task<CategoryDto?> UpdateAsync(int id, UpdateCategoryDto dto)
        {
            var category = await _context.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return null;

            if (!category.Name.Equals(dto.Name, StringComparison.OrdinalIgnoreCase))
            {
                var baseSlug = GenerateSlug(dto.Name);
                category.Slug = await EnsureUniqueSlugAsync(baseSlug, excludeId: id);
            }

            if (dto.IconFile != null)
                category.Icon = await _cloudinaryService.UploadImageAsync(dto.IconFile, "categories/icons");
            else if (!string.IsNullOrWhiteSpace(dto.Icon))
                category.Icon = dto.Icon;

            category.Name = dto.Name.Trim();
            category.ParentId = dto.ParentId;
            category.Color = dto.Color;
            category.SortOrder = dto.SortOrder;
            category.IsActive = dto.IsActive;
            category.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return MapToDto(category, category.Products.Count);
        }

        public async Task<CategoryDto?> ToggleStatusAsync(int id)
        {
            var category = await _context.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return null;

            category.IsActive = !category.IsActive;
            category.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return MapToDto(category, category.Products.Count);
        }

        // POLYMORPHISM: overrides BaseService.DeleteAsync with category-specific rules.
        public override async Task<bool> DeleteAsync(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Products)
                .Include(c => c.InverseParent)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null) return false;

            if (category.Products.Any())
                throw new InvalidOperationException($"Cannot delete '{category.Name}' — it still has {category.Products.Count} product(s) assigned to it.");

            if (category.InverseParent.Any())
                throw new InvalidOperationException($"Cannot delete '{category.Name}' — it has subcategories. Delete those first.");

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
            return true;
        }

        private async Task<string> EnsureUniqueSlugAsync(string baseSlug, int? excludeId = null)
        {
            var slug = baseSlug;
            var suffix = 1;
            while (await _context.Categories.AnyAsync(c => c.Slug == slug && c.Id != excludeId))
            {
                slug = GenerateSlug(baseSlug, suffix);
                suffix++;
            }
            return slug;
        }

        private static CategoryDto MapToDto(Category c, int productCount) => new()
        {
            Id = c.Id,
            ParentId = c.ParentId,
            Name = c.Name,
            Slug = c.Slug,
            Icon = c.Icon,
            Color = c.Color,
            SortOrder = c.SortOrder,
            IsActive = c.IsActive,
            ProductCount = productCount,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt
        };




    }
}
