using EcomBackend.DTOs.Cart;
using EcomBackend.Models;
using EcomBackend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcomBackend.Services;

/// <summary>
/// Implements IShop_CartService. Every public method returns the full,
/// freshly-recomputed Shop_CartDto so the frontend can just swap its whole
/// cart state after any action — add, update, remove — instead of trying to
/// patch quantities locally and risk drifting from what's actually in the DB.
/// </summary>
public class Shop_CartService : IShop_CartService
{
    private readonly AppDbContext _db;

    public Shop_CartService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Shop_CartDto> GetCartAsync(string sessionId)
    {
        var cart = await FindCartAsync(sessionId);
        return cart is null
            ? new Shop_CartDto()
            : await BuildCartDtoAsync(cart.Id);
    }

    public async Task<Shop_CartDto> AddToCartAsync(Shop_AddToCartDto dto)
    {
        var product = await _db.Products
            .Include(p => p.Inventory)
            .FirstOrDefaultAsync(p => p.Id == dto.ProductId && p.Status == "active");

        if (product is null)
            throw new InvalidOperationException("This product is no longer available.");

        var availableStock = product.Inventory?.Quantity ?? 0;
        if (availableStock <= 0)
            throw new InvalidOperationException("This product is currently out of stock.");

        var cart = await GetOrCreateCartAsync(dto.SessionId,dto.UserId);

        var existingItem = await _db.CartItems
            .FirstOrDefaultAsync(ci => ci.CartId == cart.Id && ci.ProductId == dto.ProductId);

        if (existingItem is null)
        {
            _db.CartItems.Add(new CartItem
            {
                CartId = cart.Id,
                ProductId = dto.ProductId,
                Quantity = Math.Min(dto.Quantity, availableStock),
                AddedAt = DateTime.UtcNow,
                
                
            });
        }
        else
        {
            existingItem.Quantity = Math.Min(existingItem.Quantity + dto.Quantity, availableStock);
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return await BuildCartDtoAsync(cart.Id);
    }

    public async Task<Shop_CartDto> UpdateQuantityAsync(Shop_UpdateCartItemDto dto)
    {
        var cart = await FindCartAsync(dto.SessionId);
        if (cart is null)
            throw new InvalidOperationException("Your cart could not be found.");

        var item = await _db.CartItems
            .FirstOrDefaultAsync(ci => ci.CartId == cart.Id && ci.ProductId == dto.ProductId);

        if (item is null)
            throw new InvalidOperationException("This item is not in your cart.");

        if (dto.Quantity <= 0)
        {
            _db.CartItems.Remove(item);
        }
        else
        {
            var inventory = await _db.Inventories.FirstOrDefaultAsync(i => i.ProductId == dto.ProductId);
            var availableStock = inventory?.Quantity ?? 0;
            item.Quantity = Math.Min(dto.Quantity, Math.Max(availableStock, 0));
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return await BuildCartDtoAsync(cart.Id);
    }

    public async Task<Shop_CartDto> RemoveItemAsync(string sessionId, int productId)
    {
        var cart = await FindCartAsync(sessionId);
        if (cart is null) return new Shop_CartDto();

        var item = await _db.CartItems.FirstOrDefaultAsync(ci => ci.CartId == cart.Id && ci.ProductId == productId);
        if (item is not null)
        {
            _db.CartItems.Remove(item);
            cart.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        return await BuildCartDtoAsync(cart.Id);
    }

    public async Task<Shop_CartDto> ClearCartAsync(string sessionId)
    {
        var cart = await FindCartAsync(sessionId);
        if (cart is null) return new Shop_CartDto();

        var items = await _db.CartItems.Where(ci => ci.CartId == cart.Id).ToListAsync();
        _db.CartItems.RemoveRange(items);
        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return new Shop_CartDto { CartId = cart.Id };
    }

    public async Task<int> GetCartCountAsync(string sessionId)
    {
        var cart = await FindCartAsync(sessionId);
        if (cart is null) return 0;

        return await _db.CartItems
            .Where(ci => ci.CartId == cart.Id)
            .SumAsync(ci => (int?)ci.Quantity) ?? 0;
    }

    // ── private helpers (ENCAPSULATION) ──────────────────────────────────

    private Task<Cart?> FindCartAsync(string sessionId) =>
        _db.Carts.FirstOrDefaultAsync(c => c.SessionId == sessionId);

    private async Task<Cart> GetOrCreateCartAsync(string sessionId,int UserId)
    {
        var cart = await FindCartAsync(sessionId);
        if (cart is not null) return cart;

        cart = new Cart
        {
            SessionId = sessionId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            UserId = UserId
        };
        _db.Carts.Add(cart);
        await _db.SaveChangesAsync();
        return cart;
    }

    private async Task<Shop_CartDto> BuildCartDtoAsync(int cartId)
    {
        var cartItems = await _db.CartItems
            .Where(ci => ci.CartId == cartId)
            .Include(ci => ci.Product).ThenInclude(p => p.Brand)
            .Include(ci => ci.Product).ThenInclude(p => p.Inventory)
            .OrderByDescending(ci => ci.AddedAt)
            .AsNoTracking()
            .ToListAsync();

        var productIds = cartItems.Select(ci => ci.ProductId).ToList();

        var primaryImages = await _db.ProductImages
            .Where(pi => productIds.Contains(pi.ProductId))
            .OrderBy(pi => pi.IsPrimary ? 0 : 1)
            .ThenBy(pi => pi.SortOrder)
            .AsNoTracking()
            .ToListAsync();

        var imageMap = primaryImages
            .GroupBy(pi => pi.ProductId)
            .ToDictionary(g => g.Key, g => g.First().ImageUrl);

        var items = cartItems.Select(ci =>
        {
            var stock = ci.Product.Inventory?.Quantity ?? 0;
            return new Shop_CartItemDto
            {
                CartItemId = ci.Id,
                ProductId = ci.ProductId,
                Name = ci.Product.Name,
                Slug = ci.Product.Slug,
                Image = imageMap.GetValueOrDefault(ci.ProductId) ?? "https://placehold.co/120x120?text=No+Image",
                Brand = ci.Product.Brand?.Name,
                Price = ci.Product.Price,
                OriginalPrice = ci.Product.OriginalPrice,
                Quantity = ci.Quantity,
                LineTotal = ci.Product.Price * ci.Quantity,
                InStock = stock > 0,
                StockCount = stock,
            };
        }).ToList();

        var subtotal = items.Sum(i => i.LineTotal);
        var originalSubtotal = items.Sum(i => (i.OriginalPrice ?? i.Price) * i.Quantity);

        return new Shop_CartDto
        {
            CartId = cartId,
            Items = items,
            ItemCount = items.Sum(i => i.Quantity),
            Subtotal = subtotal,
            OriginalSubtotal = originalSubtotal,
            Discount = originalSubtotal - subtotal,
        };
    }
}
