using System.ComponentModel.DataAnnotations;

namespace EcomBackend.DTOs.Cart;

public class Shop_AddToCartDto
{
    [Required(ErrorMessage = "A session id is required")]
    public string SessionId { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Invalid product")]
    public int ProductId { get; set; }

    [Range(1, 999, ErrorMessage = "Quantity must be at least 1")]
    public int Quantity { get; set; } = 1;
    public int UserId { get; set; }
}
