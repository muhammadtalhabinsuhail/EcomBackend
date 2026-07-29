using EcomBackend.DTOs.Cart;

namespace EcomBackend.Services.Interfaces;

/// <summary>
/// Guest-cart contract. Your project doesn't have login wired up yet, so
/// carts are keyed by a SessionId the frontend generates once (a GUID kept
/// in localStorage) rather than a logged-in UserId. When you add auth later,
/// swapping SessionId lookups for UserId ones only touches this one class —
/// controllers and the frontend already talk in terms of "the current cart".
/// </summary>
public interface IShop_CartService
{
    Task<Shop_CartDto> GetCartAsync(string sessionId);
    Task<Shop_CartDto> AddToCartAsync(Shop_AddToCartDto dto);
    Task<Shop_CartDto> UpdateQuantityAsync(Shop_UpdateCartItemDto dto);
    Task<Shop_CartDto> RemoveItemAsync(string sessionId, int productId);
    Task<Shop_CartDto> ClearCartAsync(string sessionId);
    Task<int> GetCartCountAsync(string sessionId);
}
