// PSEUDOCODE:
// 1. Load category (including Products) by id. If not found return null.
// 2. Compute newName = dto.Name?.Trim(); if null, fall back to existing category.Name.
// 3. If newName differs from category.Name (case-insensitive):
//      a. Generate baseSlug from newName (non-null here).
//      b. Ensure slug is unique by calling EnsureUniqueSlugAsync(excludeId: id).
// 4. Handle icon:
//      - If dto.IconFile != null -> upload and set category.Icon.
//      - Else if dto.Icon is not null/whitespace -> set category.Icon to dto.Icon.
// 5. Assign other fields safely handling nullable value types:
//      - ParentId, Color as-is.
//      - SortOrder = dto.SortOrder ?? category.SortOrder (handles short? -> short).
//      - IsActive = dto.IsActive ?? category.IsActive (handles bool? -> bool).
//      - UpdatedAt = DateTime.UtcNow.
// 6. Save changes and return MapToDto(category, productCount).
public async Task<CategoryDto?> UpdateAsync(int id, UpdateCategoryDto dto)
{
    var category = await _context.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id);
    if (category == null) return null;

    // Determine the intended new name (trim if provided), otherwise keep existing.
    var newName = dto.Name?.Trim();

    // If the name changed (case-insensitive), regenerate slug and ensure uniqueness.
    if (!string.Equals(category.Name, newName ?? category.Name, StringComparison.OrdinalIgnoreCase))
    {
        var baseSlug = GenerateSlug(newName ?? category.Name);
        category.Slug = await EnsureUniqueSlugAsync(baseSlug, excludeId: id);
    }

    // Handle icon update/upload.
    if (dto.IconFile != null)
        category.Icon = await _cloudinaryService.UploadImageAsync(dto.IconFile, "categories/icons");
    else if (!string.IsNullOrWhiteSpace(dto.Icon))
        category.Icon = dto.Icon;

    // Assign fields, safely handling nullable DTO members.
    category.Name = newName ?? category.Name;
    category.ParentId = dto.ParentId;
    category.Color = dto.Color;
    category.SortOrder = dto.SortOrder ?? category.SortOrder;
    category.IsActive = dto.IsActive ?? category.IsActive;
    category.UpdatedAt = DateTime.UtcNow;

    await _context.SaveChangesAsync();
    return MapToDto(category, category.Products.Count);
}
