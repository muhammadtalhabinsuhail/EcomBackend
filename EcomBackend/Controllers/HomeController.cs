using EcomBackend.DTOs.Cart;
using EcomBackend.DTOs.Home;
using EcomBackend.Models;
using EcomBackend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EcomBackend.Controllers;

/// <summary>
/// Everything the Home page and the cart icon/page need: the home feed,
/// the newsletter signup, and cart read/write. Kept as one controller per
/// your instruction — each action still delegates to its own service
/// (IHomeService / INewsletterService / IShop_CartService), so even though
/// the endpoints live together, the business logic behind each one doesn't:
/// this controller only wires HTTP verbs/routes to the right service call
/// and shapes the response, nothing more.
/// </summary>
[Route("api/[controller]")]
public class HomeController : BaseApiController
{
    private readonly IHomeService _homeService;
    private readonly INewsletterService _newsletterService;
    private readonly IShop_CartService _cartService;
    private readonly ILogger<HomeController> _logger;
    private readonly AppDbContext _db;
    public HomeController(
        IHomeService homeService,
        INewsletterService newsletterService,
        IShop_CartService cartService,
        ILogger<HomeController> logger, AppDbContext db)
    {
        _homeService = homeService;
        _newsletterService = newsletterService;
        _cartService = cartService;
        _logger = logger;
        _db=db;
    }

    // ── Home feed ──────────────────────────────────────────────────────────

    /// <summary>
    /// GET /api/home
    /// Hero slides, categories, featured products, best sellers, new
    /// arrivals, flash sale items, brands and testimonials — everything
    /// Home.tsx renders, in one call.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetHomeFeed()
    {
        try
        {
            var feed = await _homeService.GetHomeFeedAsync();
            return Success(feed, "Home feed loaded");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to build home feed");
            return ServerErrorResponse("Something went wrong while loading the homepage. Please refresh.");
        }
    }

    // ── Newsletter ─────────────────────────────────────────────────────────

    /// <summary>POST /api/home/newsletter — the "Get 10% Off" subscribe form.</summary>
    [HttpPost("newsletter")]
    public async Task<IActionResult> SubscribeNewsletter([FromBody] NewsletterSubscribeDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            return BadRequestResponse("Please enter a valid email address.", errors);
        }

        try
        {
            var (success, message) = await _newsletterService.SubscribeAsync(dto);
            return success ? Success<object?>(null, message) : BadRequestResponse(message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Newsletter subscription failed for {Email}", dto.Email);
            return ServerErrorResponse("Something went wrong while subscribing. Please try again.");
        }
    }

    // ── Cart ───────────────────────────────────────────────────────────────
    // Guest carts, keyed by a SessionId the frontend generates once (a GUID
    // kept in localStorage) — see IShop_CartService for why.

    /// <summary>GET /api/home/cart?sessionId=... — full cart for Cart.tsx.</summary>
    [HttpGet("cart")]
    public async Task<IActionResult> GetCart([FromQuery] string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return BadRequestResponse("Missing session id.");

        try
        {
            var cart = await _cartService.GetCartAsync(sessionId);
            return Success(cart);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load cart for session {SessionId}", sessionId);
            return ServerErrorResponse("Something went wrong while loading your cart.");
        }
    }

    /// <summary>GET /api/home/cart/count?sessionId=... — lightweight badge count for the Navbar.</summary>
    [HttpGet("cart/count")]
    public async Task<IActionResult> GetCartCount([FromQuery] string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return Success(0);

        try
        {
            var count = await _cartService.GetCartCountAsync(sessionId);
            return Success(count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get cart count for session {SessionId}", sessionId);
            return ServerErrorResponse("Something went wrong while loading your cart.");
        }
    }

    /// <summary>POST /api/home/cart/add — the "Add to Cart" button on ProductDetail.tsx.</summary>
    [HttpPost("cart/add")]
    public async Task<IActionResult> AddToCart([FromBody] Shop_AddToCartDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            return BadRequestResponse("Please check the item you're trying to add.", errors);
        }

        try
        {
            var cart = await _cartService.AddToCartAsync(dto);
            return Success(cart, "Added to cart!");
        }
        catch (InvalidOperationException ex)
        {
            // Expected, user-facing failures (out of stock, product removed, etc.)
            return BadRequestResponse(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add product {ProductId} to cart for session {SessionId}", dto.ProductId, dto.SessionId);
            return ServerErrorResponse("Something went wrong while adding this item to your cart.");
        }
    }

    /// <summary>PUT /api/home/cart/update — quantity +/- controls on Cart.tsx.</summary>
    [HttpPut("cart/update")]
    public async Task<IActionResult> UpdateCartItem([FromBody] Shop_UpdateCartItemDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            return BadRequestResponse("Please check the quantity you entered.", errors);
        }

        try
        {
            var cart = await _cartService.UpdateQuantityAsync(dto);
            return Success(cart);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequestResponse(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update product {ProductId} in cart for session {SessionId}", dto.ProductId, dto.SessionId);
            return ServerErrorResponse("Something went wrong while updating your cart.");
        }
    }

    /// <summary>DELETE /api/home/cart/remove?sessionId=&productId= — the trash icon on Cart.tsx.</summary>
    [HttpDelete("cart/remove")]
    public async Task<IActionResult> RemoveCartItem([FromQuery] string sessionId, [FromQuery] int productId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return BadRequestResponse("Missing session id.");

        try
        {
            var cart = await _cartService.RemoveItemAsync(sessionId, productId);
            return Success(cart, "Item removed from cart");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to remove product {ProductId} from cart for session {SessionId}", productId, sessionId);
            return ServerErrorResponse("Something went wrong while removing this item.");
        }
    }

    /// <summary>DELETE /api/home/cart/clear?sessionId= — used after a successful checkout.</summary>
    [HttpDelete("cart/clear")]
    public async Task<IActionResult> ClearCart([FromQuery] string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return BadRequestResponse("Missing session id.");

        try
        {
            var cart = await _cartService.ClearCartAsync(sessionId);
            return Success(cart);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clear cart for session {SessionId}", sessionId);
            return ServerErrorResponse("Something went wrong while clearing your cart.");
        }
    }

    // GET api/customer/addresses
    [HttpGet("addresses")]
    [Authorize]
    public async Task<IActionResult> GetMyAddresses()
    {
        var userId = CurrentUserId(); // TODO: remove "?? 1" fallback once JWT auth is enforced

        var addresses = await _db.UserAddresses
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault)
            .Select(a => new
            {
                id = a.Id,
                label = a.Label,
                fullName = a.FullName,
                phone = a.Phone,
                addressLine1 = a.AddressLine1,
                addressLine2 = a.AddressLine2,
                city = a.City,
                state = a.State,
                postalCode = a.PostalCode,
                country = a.Country,
                isDefault = a.IsDefault
            })
            .ToListAsync();

        return Ok(addresses);
    }

    private int CurrentUserId() =>
     int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);


    // POST api/customer/orders — places the real order and empties the cart
    [HttpPost("orders")]
    [Authorize]
    public async Task<IActionResult> PlaceOrder([FromBody] PlaceOrderRequest req)
    {
        var userId = CurrentUserId(); // TODO: remove "?? 1" fallback once JWT auth is enforced

        var cartItems = await _db.CartItems
            .Include(ci => ci.Product)
            .Where(ci => ci.Cart.UserId == userId)
            .ToListAsync();

        if (cartItems.Count == 0)
            return BadRequest(new { message = "Your cart is empty." });

        var subtotal = cartItems.Sum(ci => ci.Product.Price * ci.Quantity);
        var shippingFee = subtotal >= 50 ? 0 : 5.99m;
        var tax = Math.Round(subtotal * 0.08m, 2);
        var total = subtotal + shippingFee + tax;

        var order = new Order
        {
            UserId = userId,
            Status = "pending",
            Subtotal = subtotal,
            DiscountAmount = 0,
            ShippingFee = shippingFee,
            TaxAmount = tax,
            TotalAmount = total,
            PaymentMethod = "cash_on_delivery",
            PaymentStatus = "pending",
            ShippingAddress = System.Text.Json.JsonSerializer.Serialize(req.ShippingAddress),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        //foreach (var ci in cartItems)
        //{
        //    order.OrderItems.Add(new OrderItem
        //    {
        //        ProductId = ci.ProductId,
        //        ProductNameSnapshot = ci.Product.Name,
        //        ProductImageSnapshot =  ci.Product.ProductImage != null
        //            ?  ci.Product.ProductImage.FirstOrDefaultAsync(i => i.IsPrimary)?.ImageUrl
        //            : null,
        //        ProductSkuSnapshot = ci.Product.Sku,
        //        Quantity = ci.Quantity,
        //        UnitPrice = ci.Product.Price,
        //        OriginalUnitPrice = ci.Product.OriginalPrice
        //    });
        //}

        foreach (var ci in cartItems)
        {
            order.OrderItems.Add(new OrderItem
            {
                ProductId = ci.ProductId,
                ProductNameSnapshot = ci.Product.Name,
                ProductImageSnapshot = ci.Product.ProductImage?.ImageUrl,
                ProductSkuSnapshot = ci.Product.Sku,
                Quantity = ci.Quantity,
                UnitPrice = ci.Product.Price,
                OriginalUnitPrice = ci.Product.OriginalPrice
            });
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(); // save first so order.Id exists for the history row

        _db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            Status = "pending",
            Note = "Order placed by customer.",
            CreatedAt = DateTime.UtcNow
        });

        _db.CartItems.RemoveRange(cartItems);
        await _db.SaveChangesAsync();

        return Ok(new { orderId = order.Id });
    }

    // GET api/customer/orders/5 — polled by OrderSuccess.tsx so admin status changes show up live
    [HttpGet("orders/{id:int}")]
    [Authorize]
    public async Task<IActionResult> GetOrderStatus(int id)
    {
        var userId = CurrentUserId();

        var order = await _db.Orders
            .Where(o => o.Id == id && o.UserId == userId)
            .Select(o => new
            {
                id = o.Id,
                status = o.Status,
                paymentStatus = o.PaymentStatus,
                createdAt = o.CreatedAt,
                totalAmount = o.TotalAmount
            })
            .FirstOrDefaultAsync();

        if (order == null) return NotFound(new { message = "Order not found." });
        return Ok(order);
    }





}
