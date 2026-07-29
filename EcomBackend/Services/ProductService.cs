using EcomBackend.Auth.Services.Interfaces;
using EcomBackend.DTOs;
using EcomBackend.Interfaces;
using EcomBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace EcomBackend.Services
{
    /// <summary>
    /// INHERITANCE: reuses GenerateSlug()/GenerateSku() from BaseService.
    /// POLYMORPHISM: overrides DeleteAsync with product-specific cascade cleanup
    /// (inventory row + image) — a different override to the one in CategoryService,
    /// same abstract contract.
    /// </summary>
    public class ProductService : BaseService, IProductService
    {
        private readonly ICloudinaryService _cloudinaryService;
        private readonly IEmailService _emailService;

        public ProductService(AppDbContext context, ICloudinaryService cloudinaryService, IEmailService emailService)
            : base(context)
        {
            _cloudinaryService = cloudinaryService;
            _emailService = emailService;
        }

        public async Task<AdminPagedResult<ProductListItemDto>> GetAllAsync(string? search, string? category, int page, int pageSize)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Include(p => p.Inventory)
                .Include(p => p.ProductImage)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(p =>
                    p.Name.ToLower().Contains(s) ||
                    p.Sku.ToLower().Contains(s) ||
                    (p.Brand != null && p.Brand.Name.ToLower().Contains(s)));
            }

            if (!string.IsNullOrWhiteSpace(category) && category != "All")
                query = query.Where(p => p.Category.Name == category);

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ProductListItemDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Sku = p.Sku,
                    BrandName = p.Brand != null ? p.Brand.Name : null,
                    CategoryName = p.Category.Name,
                    Price = p.Price,
                    OriginalPrice = p.OriginalPrice,
                    DiscountPct = p.DiscountPct,
                    Stock = p.Inventory != null ? p.Inventory.Quantity : 0,
                    Rating = p.Rating,
                    Badge = p.Badge,
                    Status = p.Status,
                    ImageUrl = p.ProductImage != null ? p.ProductImage.ImageUrl : null
                })
                .ToListAsync();

            return new AdminPagedResult<ProductListItemDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<ProductDto?> GetByIdAsync(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Include(p => p.Inventory)
                .Include(p => p.ProductImage)
                .FirstOrDefaultAsync(p => p.Id == id);

            return product == null ? null : MapToDto(product);
        }

        public async Task<ProductDto> CreateAsync(CreateProductDto dto, int? adminId)
        {
            var baseSlug = GenerateSlug(dto.Name);
            var slug = await EnsureUniqueSlugAsync(baseSlug);
            var sku = await ResolveSkuAsync(dto.Sku, dto.Name, excludeId: null);

            string? imageUrl = dto.ImageUrl;
            if (dto.ImageFile != null)
                imageUrl = await _cloudinaryService.UploadImageAsync(dto.ImageFile, "products");

            var product = new Product
            {
                Name = dto.Name.Trim(),
                Slug = slug,
                Sku = sku,
                CategoryId = dto.CategoryId,
                BrandId = dto.BrandId,
                Description = dto.Description,
                Price = dto.Price,
                OriginalPrice = dto.OriginalPrice,
                DiscountPct = CalculateDiscountPct(dto.Price, dto.OriginalPrice),
                Badge = NormalizeBadge(dto.Badge),
                Rating = 0,
                ReviewCount = 0,
                Status = dto.Status ?? "active",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            _context.Inventories.Add(new Inventory
            {
                ProductId = product.Id,
                Quantity = dto.Stock,
                LowStockThreshold = 10,
                UpdatedAt = DateTime.UtcNow
            });

            if (!string.IsNullOrWhiteSpace(imageUrl))
            {
                _context.ProductImages.Add(new ProductImage
                {
                    ProductId = product.Id,
                    ImageUrl = imageUrl,
                    IsPrimary = true,
                    SortOrder = 0
                });
            }

            _context.InventoryLogs.Add(new InventoryLog
            {
                ProductId = product.Id,
                AdminId = adminId,
                ChangeType = InventoryChangeTypes.Initial,
                QuantityBefore = 0,
                QuantityDelta = dto.Stock,
                QuantityAfter = dto.Stock,
                Note = "Product created",
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            return (await GetByIdAsync(product.Id))!;
        }

        public async Task<ProductDto?> UpdateAsync(int id, UpdateProductDto dto, int? adminId)
        {
            var product = await _context.Products
                .Include(p => p.Inventory)
                .Include(p => p.ProductImage)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null) return null;

            if (!product.Name.Equals(dto.Name, StringComparison.OrdinalIgnoreCase))
            {
                var baseSlug = GenerateSlug(dto.Name);
                product.Slug = await EnsureUniqueSlugAsync(baseSlug, excludeId: id);
            }

            if (dto.ImageFile != null)
            {
                var imageUrl = await _cloudinaryService.UploadImageAsync(dto.ImageFile, "products");
                if (product.ProductImage != null)
                {
                    product.ProductImage.ImageUrl = imageUrl;
                }
                else
                {
                    _context.ProductImages.Add(new ProductImage { ProductId = product.Id, ImageUrl = imageUrl, IsPrimary = true, SortOrder = 0 });
                }
            }
            else if (!string.IsNullOrWhiteSpace(dto.ImageUrl) && product.ProductImage != null)
            {
                product.ProductImage.ImageUrl = dto.ImageUrl;
            }

            product.Name = dto.Name.Trim();
            product.CategoryId = dto.CategoryId;
            product.BrandId = dto.BrandId;
            if (!string.IsNullOrWhiteSpace(dto.Sku))
                product.Sku = await ResolveSkuAsync(dto.Sku, dto.Name, excludeId: id);
            product.Description = dto.Description;
            product.Price = dto.Price;
            product.OriginalPrice = dto.OriginalPrice;
            product.DiscountPct = CalculateDiscountPct(dto.Price, dto.OriginalPrice);
            product.Badge = NormalizeBadge(dto.Badge);
            product.Status = dto.Status ?? product.Status;
            product.UpdatedAt = DateTime.UtcNow;

            // Keep inventory in sync + log the change + fire a low-stock email if needed.
            if (product.Inventory != null && product.Inventory.Quantity != dto.Stock)
            {
                var before = product.Inventory.Quantity;
                product.Inventory.Quantity = dto.Stock;
                product.Inventory.UpdatedAt = DateTime.UtcNow;

                _context.InventoryLogs.Add(new InventoryLog
                {
                    ProductId = product.Id,
                    AdminId = adminId,
                    ChangeType = InventoryChangeTypes.ForDelta(dto.Stock - before),
                    QuantityBefore = before,
                    QuantityDelta = dto.Stock - before,
                    QuantityAfter = dto.Stock,
                    Note = "Updated via Edit Product form",
                    CreatedAt = DateTime.UtcNow
                });

                if (dto.Stock <= product.Inventory.LowStockThreshold)
                {
                    await _emailService.SendLowStockAlertAsync(product.Name, product.Sku, dto.Stock, product.Inventory.LowStockThreshold);
                }
            }

            await _context.SaveChangesAsync();
            return await GetByIdAsync(id);
        }

        public async Task<ProductDto?> UpdateStockAsync(int id, UpdateStockDto dto, int? adminId)
        {
            var product = await _context.Products.Include(p => p.Inventory).FirstOrDefaultAsync(p => p.Id == id);
            if (product?.Inventory == null) return null;

            var before = product.Inventory.Quantity;
            product.Inventory.Quantity = dto.Stock;
            product.Inventory.UpdatedAt = DateTime.UtcNow;

            _context.InventoryLogs.Add(new InventoryLog
            {
                ProductId = id,
                AdminId = adminId,
                ChangeType = InventoryChangeTypes.ForDelta(dto.Stock - before),
                QuantityBefore = before,
                QuantityDelta = dto.Stock - before,
                QuantityAfter = dto.Stock,
                Note = dto.Note,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            if (dto.Stock <= product.Inventory.LowStockThreshold)
                await _emailService.SendLowStockAlertAsync(product.Name, product.Sku, dto.Stock, product.Inventory.LowStockThreshold);

            return await GetByIdAsync(id);
        }

        // POLYMORPHISM: a different override of the same BaseService.DeleteAsync contract.
        public override async Task<bool> DeleteAsync(int id)
        {
            var product = await _context.Products
                .Include(p => p.Inventory)
                .Include(p => p.ProductImage)
                .Include(p => p.ProductSpecifications)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null) return false;

            if (product.Inventory != null) _context.Inventories.Remove(product.Inventory);
            if (product.ProductImage != null) _context.ProductImages.Remove(product.ProductImage);
            if (product.ProductSpecifications.Any()) _context.ProductSpecifications.RemoveRange(product.ProductSpecifications);

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<BrandDto>> GetBrandsAsync()
        {
            return await _context.Brands
                .Where(b => b.IsActive)
                .OrderBy(b => b.Name)
                .Select(b => new BrandDto { Id = b.Id, Name = b.Name })
                .ToListAsync();
        }

        public async Task<List<InventoryItemDto>> GetInventoryAsync()
        {
            return await _context.Products
                .Include(p => p.Inventory)
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Include(p => p.ProductImage)
                .Where(p => p.Inventory != null)
                .OrderBy(p => p.Name)
                .Select(p => new InventoryItemDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Sku = p.Sku,
                    ImageUrl = p.ProductImage != null ? p.ProductImage.ImageUrl : null,
                    BrandName = p.Brand != null ? p.Brand.Name : null,
                    CategoryName = p.Category.Name,
                    Stock = p.Inventory!.Quantity,
                    MinStock = p.Inventory!.LowStockThreshold
                })
                .ToListAsync();
        }

        public async Task<List<InventoryLogDto>> GetInventoryHistoryAsync(int productId)
        {
            return await _context.InventoryLogs
                .Include(l => l.Admin)
                .Where(l => l.ProductId == productId)
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => new InventoryLogDto
                {
                    Id = l.Id,
                    ChangeType = l.ChangeType,
                    QuantityBefore = l.QuantityBefore,
                    QuantityDelta = l.QuantityDelta,
                    QuantityAfter = l.QuantityAfter,
                    Note = l.Note,
                    AdminName = l.Admin != null ? l.Admin.FirstName + " " + l.Admin.LastName : null,
                    CreatedAt = l.CreatedAt
                })
                .ToListAsync();
        }

        private async Task<string> EnsureUniqueSlugAsync(string baseSlug, int? excludeId = null)
        {
            var slug = baseSlug;
            var suffix = 1;
            while (await _context.Products.AnyAsync(p => p.Slug == slug && p.Id != excludeId))
            {
                slug = GenerateSlug(baseSlug, suffix);
                suffix++;
            }
            return slug;
        }

        // If the admin typed a SKU, it must be unique — fail fast with a clean, catchable
        // error rather than letting Postgres' unique constraint throw a raw 500.
        // If left blank, auto-generate one and retry on the (rare) random collision.
        private async Task<string> ResolveSkuAsync(string? requestedSku, string productName, int? excludeId)
        {
            if (!string.IsNullOrWhiteSpace(requestedSku))
            {
                var sku = requestedSku.Trim();
                var taken = await _context.Products.AnyAsync(p => p.Sku == sku && p.Id != excludeId);
                if (taken)
                    throw new InvalidOperationException($"SKU '{sku}' is already in use by another product. Please choose a different one or leave it blank to auto-generate.");
                return sku;
            }

            const int maxAttempts = 10;
            for (var attempt = 0; attempt < maxAttempts; attempt++)
            {
                var candidate = GenerateSku(productName);
                var taken = await _context.Products.AnyAsync(p => p.Sku == candidate && p.Id != excludeId);
                if (!taken) return candidate;
            }

            throw new InvalidOperationException("Could not generate a unique SKU. Please enter one manually.");
        }

        private static string? NormalizeBadge(string? badge) =>
            string.IsNullOrWhiteSpace(badge) ? null : badge.Trim().ToLowerInvariant();

        private static short? CalculateDiscountPct(decimal price, decimal? originalPrice)
        {
            if (originalPrice == null || originalPrice <= 0 || originalPrice <= price) return null;
            return (short)Math.Round((1 - price / originalPrice.Value) * 100);
        }

        private static ProductDto MapToDto(Product p) => new()
        {
            Id = p.Id,
            Name = p.Name,
            Slug = p.Slug,
            Sku = p.Sku,
            Description = p.Description,
            Price = p.Price,
            OriginalPrice = p.OriginalPrice,
            DiscountPct = p.DiscountPct,
            Badge = p.Badge,
            Rating = p.Rating,
            ReviewCount = p.ReviewCount,
            Status = p.Status,
            CategoryId = p.CategoryId,
            CategoryName = p.Category?.Name ?? "",
            BrandId = p.BrandId,
            BrandName = p.Brand?.Name,
            Stock = p.Inventory?.Quantity ?? 0,
            LowStockThreshold = p.Inventory?.LowStockThreshold ?? 10,
            ImageUrl = p.ProductImage?.ImageUrl,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        };
    }
}