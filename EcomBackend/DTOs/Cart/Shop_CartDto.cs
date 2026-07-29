namespace EcomBackend.DTOs.Cart;

/// <summary>
/// The whole-cart payload Cart.tsx renders, and the Navbar badge count
/// derives its number from (Items.Sum(i => i.Quantity)).
/// </summary>
public class Shop_CartDto
{
    public int CartId { get; set; }
    public List<Shop_CartItemDto> Items { get; set; } = new();
    public int ItemCount { get; set; }
    public decimal Subtotal { get; set; }
    public decimal OriginalSubtotal { get; set; }
    public decimal Discount { get; set; }
}
