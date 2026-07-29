using EcomBackend.Models;

namespace EcomBackend.Services
{
    /// <summary>
    /// INHERITANCE: common plumbing (db context + slug helpers) lives here once and is
    /// inherited by CategoryService and ProductService instead of being copy-pasted.
    ///
    /// POLYMORPHISM: DeleteAsync is declared abstract here and each subclass provides its
    /// own implementation (Category checks for children/products, Product cleans up
    /// inventory/images) — calling code just does "await service.DeleteAsync(id)" and the
    /// correct version runs depending on the concrete type, without the caller knowing which.
    /// </summary>
    public abstract class BaseService
    {
        protected readonly AppDbContext _context;

        protected BaseService(AppDbContext context)
        {
            _context = context;
        }

        // Every entity in this project needs a unique, url-safe slug generated from its name.
        // Overload #1 - simple case.
        protected virtual string GenerateSlug(string name)
        {
            return GenerateSlug(name, 0);
        }

        // Overload #2 - compile-time polymorphism (method overloading): appends a numeric
        // suffix when a slug collision is detected by the caller.
        protected virtual string GenerateSlug(string name, int uniqueSuffix)
        {
            var slug = name.Trim().ToLowerInvariant();
            slug = System.Text.RegularExpressions.Regex.Replace(slug, @"[^a-z0-9\s-]", "");
            slug = System.Text.RegularExpressions.Regex.Replace(slug, @"\s+", "-").Trim('-');
            return uniqueSuffix > 0 ? $"{slug}-{uniqueSuffix}" : slug;
        }

        protected string GenerateSku(string prefix)
        {
            var random = new Random().Next(1000, 9999);
            var cleanPrefix = new string(prefix.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            cleanPrefix = cleanPrefix.Length >= 4 ? cleanPrefix[..4] : cleanPrefix.PadRight(4, 'X');
            return $"{cleanPrefix}-{random}";
        }

        // Abstract => must be overridden => POLYMORPHISM.
        public abstract Task<bool> DeleteAsync(int id);
    }
}




