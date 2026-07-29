namespace EcomBackend.DTOs.Cart;

public class Shop_CartItemDto
{
    public int CartItemId { get; set; }
    public int ProductId { get; set; }
    public string Name { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string Image { get; set; } = null!;
    public string? Brand { get; set; }
    public decimal Price { get; set; }
    public decimal? OriginalPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
    public bool InStock { get; set; }
    public int StockCount { get; set; }
}
