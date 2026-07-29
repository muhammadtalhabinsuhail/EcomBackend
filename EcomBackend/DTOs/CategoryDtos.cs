using Microsoft.AspNetCore.Http;

namespace EcomBackend.DTOs
{
    // ---------- Response shape sent back to the Next.js admin panel ----------
    public class CategoryDto
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public string Name { get; set; } = null!;
        public string Slug { get; set; } = null!;
        public string? Icon { get; set; }          // Cloudinary URL
        public string? Color { get; set; }
        public short SortOrder { get; set; }
        public bool IsActive { get; set; }
        public int ProductCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    // ---------- Used on POST api/admin/categories (multipart/form-data) ----------
    public class CreateCategoryDto
    {
        public string Name { get; set; } = null!;
        public int? ParentId { get; set; }
        public string? Color { get; set; }
        public short SortOrder { get; set; } = 0;
        public bool IsActive { get; set; } = true;

        // Either an uploaded file (goes to Cloudinary) OR a direct URL/emoji string
        public IFormFile? IconFile { get; set; }
        public string? Icon { get; set; }
    }

    // ---------- Used on PUT api/admin/categories/{id} (multipart/form-data) ----------
    public class UpdateCategoryDto
    {
        public string Name { get; set; } = null!;
        public int? ParentId { get; set; }
        public string? Color { get; set; }

        public short SortOrder { get; set; }
        public bool IsActive { get; set; }
        public IFormFile? IconFile { get; set; }
        public string? Icon { get; set; }
    }
}
