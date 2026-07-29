using EcomBackend.Auth.Services.Interfaces;
using EcomBackend.DTOs;
using EcomBackend.DTOs.Common;
using EcomBackend.DTOs.Products;
using EcomBackend.Interfaces;
using EcomBackend.Models;
using EcomBackend.Services.Base;
using EcomBackend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcomBackend.Services;

/// <summary>
/// Concrete implementation of IProductService. Extends ProductQueryServiceBase
/// (INHERITANCE) to reuse the active-product query + entity-to-DTO mapping,
/// and is injected into controllers only via the IProductService abstraction
/// (ABSTRACTION) — Program.cs is the only place that knows this class exists.
/// </summary>
public class Product_Service : ProductQueryServiceBase, IProduct_Service
{

    private readonly ICloudinaryService _cloudinaryService;
    private readonly IEmailService _emailService;

    public Product_Service(AppDbContext context, ICloudinaryService cloudinaryService, IEmailService emailService)
             : base(context)
    {
        _cloudinaryService = cloudinaryService;
        _emailService = emailService;
    }

    public async Task<PagedResult<ProductSummaryDto>> GetProductsAsync(ProductQueryParams query)
    {
        var products = ActiveProductsQuery();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            products = products.Where(p =>
                p.Name.ToLower().Contains(term) ||
                (p.Brand != null && p.Brand.Name.ToLower().Contains(term)) ||
                p.Category.Name.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.CategorySlug) && query.CategorySlug != "All")
        {
            products = products.Where(p => p.Category.Slug == query.CategorySlug);
        }

        if (query.Brands is { Count: > 0 })
        {
            products = products.Where(p => p.Brand != null && query.Brands.Contains(p.Brand.Name));
        }

        if (query.MinPrice.HasValue)
        {
            products = products.Where(p => p.Price >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue)
        {
            products = products.Where(p => p.Price <= query.MaxPrice.Value);
        }

        if (query.MinRating.HasValue)
        {
            products = products.Where(p => p.Rating >= query.MinRating.Value);
        }

        if (query.InStockOnly == true)
        {
            products = products.Where(p => p.Inventory != null && p.Inventory.Quantity > 0);
        }

        if (!string.IsNullOrWhiteSpace(query.Badge))
        {
            products = products.Where(p => p.Badge == query.Badge);
        }

        products = ApplySort(products, query.Sort);

        var totalItems = await products.CountAsync();

        var pageEntities = await products
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        var imageMap = await GetPrimaryImagesAsync(pageEntities.Select(p => p.Id));

        var items = pageEntities
            .Select(p => MapToSummary(p, imageMap.GetValueOrDefault(p.Id)))
            .ToList();

        return new PagedResult<ProductSummaryDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalItems = totalItems,
        };
    }




  


    private static string GenerateSku(string name)
    {
        var prefix = System.Text.RegularExpressions.Regex.Replace(name.ToUpperInvariant(), @"[^A-Z0-9]", "");
        prefix = prefix.Length >= 3 ? prefix[..3] : prefix.PadRight(3, 'X');
        var random = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        return $"{prefix}-{random}";
    }

     private static string GenerateSlug(string name, int suffix = 0)
    {
        var slug = System.Text.RegularExpressions.Regex
            .Replace(name.ToLowerInvariant().Trim(), @"[^a-z0-9]+", "-")
            .Trim('-');
        return suffix > 0 ? $"{slug}-{suffix}" : slug;
    }


    public async Task<ProductDetailDto?> GetProductByIdAsync(int id)
    {
        var product = await ActiveProductsQuery().FirstOrDefaultAsync(p => p.Id == id);
        return product is null ? null : await BuildDetailDtoAsync(product);
    }

    public async Task<ProductDetailDto?> GetProductBySlugAsync(string slug)
    {
        var product = await ActiveProductsQuery().FirstOrDefaultAsync(p => p.Slug == slug);
        return product is null ? null : await BuildDetailDtoAsync(product);
    }

    public async Task<List<ProductSummaryDto>> GetFeaturedAsync(int count)
    {
        var products = await ActiveProductsQuery()
            .OrderByDescending(p => p.Rating)
            .ThenByDescending(p => p.ReviewCount)
            .Take(count)
            .ToListAsync();

        return await MapManyAsync(products);
    }

    public async Task<List<ProductSummaryDto>> GetByBadgeAsync(string badge, int count)
    {
        var products = await ActiveProductsQuery()
            .Where(p => p.Badge == badge)
            .OrderByDescending(p => p.CreatedAt)
            .Take(count)
            .ToListAsync();

        return await MapManyAsync(products);
    }

    public async Task<List<ProductSummaryDto>> GetNewArrivalsAsync(int count)
    {
        var products = await ActiveProductsQuery()
            .OrderByDescending(p => p.CreatedAt)
            .Take(count)
            .ToListAsync();

        return await MapManyAsync(products);
    }

    public async Task<List<ProductSummaryDto>> GetRelatedAsync(int productId, int count)
    {
        var current = await Db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId);
        if (current is null) return new List<ProductSummaryDto>();

        var products = await ActiveProductsQuery()
            .Where(p => p.CategoryId == current.CategoryId && p.Id != productId)
            .OrderByDescending(p => p.Rating)
            .Take(count)
            .ToListAsync();

        return await MapManyAsync(products);
    }

    public async Task<List<string>> GetActiveBrandNamesAsync(int count)
    {
        return await ActiveProductsQuery()
            .Where(p => p.Brand != null)
            .Select(p => p.Brand!.Name)
            .Distinct()
            .Take(count)
            .ToListAsync();
    }

    // ── private helpers (ENCAPSULATION: implementation detail, not exposed) ──

    private async Task<List<ProductSummaryDto>> MapManyAsync(List<Product> products)
    {
        var imageMap = await GetPrimaryImagesAsync(products.Select(p => p.Id));
        return products.Select(p => MapToSummary(p, imageMap.GetValueOrDefault(p.Id))).ToList();
    }

    private async Task<ProductDetailDto> BuildDetailDtoAsync(Product p)
    {
        var images = await Db.ProductImages
            .Where(pi => pi.ProductId == p.Id)
            .OrderBy(pi => pi.IsPrimary ? 0 : 1)
            .ThenBy(pi => pi.SortOrder)
            .Select(pi => pi.ImageUrl)
            .AsNoTracking()
            .ToListAsync();

        var specs = await Db.ProductSpecifications
            .Where(s => s.ProductId == p.Id)
            .OrderBy(s => s.SortOrder)
            .AsNoTracking()
            .ToListAsync();

        var reviews = await Db.Reviews
            .Where(r => r.ProductId == p.Id && r.Status == "published")
            .Include(r => r.User)
            .OrderByDescending(r => r.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        var summary = MapToSummary(p, images.FirstOrDefault());

        return new ProductDetailDto
        {
            Id = summary.Id,
            Name = summary.Name,
            Slug = summary.Slug,
            Price = summary.Price,
            OriginalPrice = summary.OriginalPrice,
            Discount = summary.Discount,
            Rating = summary.Rating,
            ReviewCount = summary.ReviewCount,
            Image = summary.Image,
            Brand = summary.Brand,
            Category = summary.Category,
            Badge = summary.Badge,
            InStock = summary.InStock,
            Sku = p.Sku,
            Description = p.Description,
            StockCount = p.Inventory?.Quantity ?? 0,
            CategorySlug = p.Category.Slug,
            Images = images.Count > 0 ? images : new List<string> { summary.Image },
            Specifications = specs.Select(s => new SpecificationDto { Key = s.SpecKey, Value = s.SpecValue }).ToList(),
            Reviews = reviews.Select(r => new ReviewDto
            {
                Id = r.Id,
                User = $"{r.User.FirstName} {(r.User.LastName.Length > 0 ? r.User.LastName[..1] : "")}.",
                Avatar = $"https://i.pravatar.cc/40?u=user{r.UserId}",
                Rating = r.Rating,
                Date = r.CreatedAt.ToString("MMM d, yyyy"),
                Title = r.Title,
                Comment = r.Comment,
                Helpful = r.HelpfulCount,
                Verified = r.IsVerified,
            }).ToList(),
        };
    }






    public async Task<PagedResult<ProductListItemDto>> GetAllAsync(string? search, string? category, int page, int pageSize)
    {
        var query = Db.Products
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

        return new PagedResult<ProductListItemDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<ProductDto?> GetByIdAsync(int id)
    {
        var product = await Db.Products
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

        Db.Products.Add(product);
        await Db.SaveChangesAsync();

        Db.Inventories.Add(new Inventory
        {
            ProductId = product.Id,
            Quantity = dto.Stock,
            LowStockThreshold = 10,
            UpdatedAt = DateTime.UtcNow
        });

        if (!string.IsNullOrWhiteSpace(imageUrl))
        {
            Db.ProductImages.Add(new ProductImage
            {
                ProductId = product.Id,
                ImageUrl = imageUrl,
                IsPrimary = true,
                SortOrder = 0
            });
        }

        Db.InventoryLogs.Add(new InventoryLog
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

        await Db.SaveChangesAsync();

        return (await GetByIdAsync(product.Id))!;
    }

    public async Task<ProductDto?> UpdateAsync(int id, UpdateProductDto dto, int? adminId)
    {
        var product = await Db.Products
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
                Db.ProductImages.Add(new ProductImage { ProductId = product.Id, ImageUrl = imageUrl, IsPrimary = true, SortOrder = 0 });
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

            Db.InventoryLogs.Add(new InventoryLog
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

        await Db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<ProductDto?> UpdateStockAsync(int id, UpdateStockDto dto, int? adminId)
    {
        var product = await Db.Products.Include(p => p.Inventory).FirstOrDefaultAsync(p => p.Id == id);
        if (product?.Inventory == null) return null;

        var before = product.Inventory.Quantity;
        product.Inventory.Quantity = dto.Stock;
        product.Inventory.UpdatedAt = DateTime.UtcNow;

        Db.InventoryLogs.Add(new InventoryLog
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

        await Db.SaveChangesAsync();

        if (dto.Stock <= product.Inventory.LowStockThreshold)
            await _emailService.SendLowStockAlertAsync(product.Name, product.Sku, dto.Stock, product.Inventory.LowStockThreshold);

        return await GetByIdAsync(id);
    }

    // POLYMORPHISM: a different override of the same BaseService.DeleteAsync contract.
    public  async Task<bool> DeleteAsync(int id)
    {
        var product = await Db.Products
            .Include(p => p.Inventory)
            .Include(p => p.ProductImage)
            .Include(p => p.ProductSpecifications)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null) return false;

        if (product.Inventory != null) Db.Inventories.Remove(product.Inventory);
        if (product.ProductImage != null) Db.ProductImages.Remove(product.ProductImage);
        if (product.ProductSpecifications.Any()) Db.ProductSpecifications.RemoveRange(product.ProductSpecifications);

        Db.Products.Remove(product);
        await Db.SaveChangesAsync();
        return true;
    }

    public async Task<List<BrandDto>> GetBrandsAsync()
    {
        return await Db.Brands
            .Where(b => b.IsActive)
            .OrderBy(b => b.Name)
            .Select(b => new BrandDto { Id = b.Id, Name = b.Name })
            .ToListAsync();
    }

    public async Task<List<InventoryItemDto>> GetInventoryAsync()
    {
        return await Db.Products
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
        return await Db.InventoryLogs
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
        while (await Db.Products.AnyAsync(p => p.Slug == slug && p.Id != excludeId))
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
            var taken = await Db.Products.AnyAsync(p => p.Sku == sku && p.Id != excludeId);
            if (taken)
                throw new InvalidOperationException($"SKU '{sku}' is already in use by another product. Please choose a different one or leave it blank to auto-generate.");
            return sku;
        }

        const int maxAttempts = 10;
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var candidate = GenerateSku(productName);
            var taken = await Db.Products.AnyAsync(p => p.Sku == candidate && p.Id != excludeId);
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
