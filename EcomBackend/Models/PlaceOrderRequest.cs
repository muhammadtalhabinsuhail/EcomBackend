namespace EcomBackend.Models
{
    public class PlaceOrderRequest
    {
        public ShippingAddressRequest ShippingAddress { get; set; } = new();
    }
}
