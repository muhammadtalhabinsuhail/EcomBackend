using System.ComponentModel.DataAnnotations;

namespace EcomBackend.DTOs.Cart;

public class Shop_UpdateCartItemDto
{
    [Required(ErrorMessage = "A session id is required")]
    public string SessionId { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Invalid product")]
    public int ProductId { get; set; }

    [Range(0, 999, ErrorMessage = "Quantity cannot be negative")]
    public int Quantity { get; set; }
}
