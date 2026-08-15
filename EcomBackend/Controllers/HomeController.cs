using EcomBackend.DTOs.Cart;
using EcomBackend.DTOs.Home;
using EcomBackend.Models;
using EcomBackend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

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









    [AllowAnonymous]
    [HttpGet("claims")]
    public IActionResult Claims()
    {
        return Ok(new
        {
            AuthHeader = Request.Headers.Authorization.ToString(),
            IsAuthenticated = User.Identity?.IsAuthenticated,
            Claims = User.Claims.Select(c => new
            {
                c.Type,
                c.Value
            })
        });
    }

    /// <summary>POST /api/home/cart/add — the "Add to Cart" button on ProductDetail.tsx.</summary>
    /// 
    [Authorize]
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
            var userId = CurrentUserId();
            dto.UserId = userId;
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
            //var product = _db.Products.FirstOrDefault(o => o.Id == ci.ProductId);
            var prodcuctImg = _db.ProductImages.FirstOrDefault(o => o.ProductId == ci.ProductId);

         

            order.OrderItems.Add(new OrderItem
            {
                ProductId = ci.ProductId,
                ProductNameSnapshot = ci.Product.Name,
                ProductImageSnapshot = prodcuctImg.ImageUrl,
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


        _db.Notifications.Add(new Notification
        {
            Type = "order",
            Title = "New Order Placed",
            Message = $"Order #{order.Id} placed — ${order.TotalAmount:F2} · {cartItems.Count} item(s)",
            ReferenceType = "order",
            ReferenceId = order.Id,
            CreatedAt = DateTime.UtcNow,
        });


        _db.CartItems.RemoveRange(cartItems);
        await _db.SaveChangesAsync();

        return Ok(new { orderId = order.Id });
    }

    // GET api/customer/orders/5 — polled by OrderSuccess.tsx so admin status changes show up live








    // =============================================================================
        
    // ---- GET /api/orders  — logged-in customer's order list -------------------
    [HttpGet("orders")]
    [Authorize]
    public async Task<IActionResult> GetMyOrders()
    {
        if (!TryGetLoggedInUserId(out var userId))
            return Unauthorized(new { message = "You must be logged in to view your orders." });

        var orders = await _db.Orders
            .Include(o => o.OrderItems)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        var result = orders.Select(o => new
        {
            id = o.Id,
            date = o.CreatedAt.ToString("MMM d, yyyy"),
            status = MapDisplayStatus(o.Status),
            total = o.TotalAmount,
            items = o.OrderItems.Select(oi => new
            {
                name = oi.ProductNameSnapshot,
                img = oi.ProductImageSnapshot ?? "/placeholder-product.png",
                qty = oi.Quantity,
            }).ToList(),
            payment = MapPaymentLabel(o.PaymentMethod),
        }).ToList();

        return Ok(result);
    }

    // ---- GET /api/orders/{id}  — logged-in customer's single order detail -----
    [HttpGet("orders/{id}")]
    [Authorize]
    public async Task<IActionResult> GetMyOrderDetail(string id)
    {
        if (!TryGetLoggedInUserId(out var userId))
            return Unauthorized(new { message = "You must be logged in to view this order." });

        if (!TryParseOrderId(id, out var orderId))
            return NotFound(new { message = $"Order '{id}' was not found." });

        var order = await _db.Orders
            .Include(o => o.OrderItems)
            .Include(o => o.OrderStatusHistories)
            .Include(o => o.User)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        // 404 (not 403) on mismatch so we don't leak whether the order exists.
        if (order is null || order.UserId != userId)
            return NotFound(new { message = $"Order '{id}' was not found." });

        var address = ParseShippingAddress(order.ShippingAddress);

        var result = new
        {
            id = FormatOrderId(order.Id),
            date = order.CreatedAt.ToString("MMM d, yyyy"),
            placedAt = order.CreatedAt.ToString("MMM d, yyyy – h:mm tt"),
            status = MapDisplayStatus(order.Status),
            items = order.OrderItems.Select(oi => new
            {
                name = oi.ProductNameSnapshot,
                sku = oi.ProductSkuSnapshot ?? "N/A",
                qty = oi.Quantity,
                price = oi.UnitPrice,
                img = oi.ProductImageSnapshot ?? "/placeholder-product.png",
            }).ToList(),
            shipping = new
            {
                name = address.fullName ?? $"{order.User.FirstName} {order.User.LastName}",
                address = address.line1 ?? "",
                city = address.city ?? "",
                state = address.state ?? "",
                zip = address.postalCode ?? "",
                phone = address.phone ?? order.User.Phone ?? "N/A",
                method = order.ShippingFee > 0 ? "Express Shipping (1-2 days)" : "Standard Shipping (3-5 days)",
            },
            payment = MapPaymentLabel(order.PaymentMethod),
            subtotal = order.Subtotal,
            shippingFee = order.ShippingFee,
            tax = order.TaxAmount,
            total = order.TotalAmount,
            timeline = BuildTimeline(order),
        };

        return Ok(result);
    }

    // =============================================================================
    //  Private helpers (still just controller methods — no new files)
    // =============================================================================

    private bool TryGetLoggedInUserId(out int userId)
    {
        userId = 0;
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value;
        return claim is not null && int.TryParse(claim, out userId);
    }

    private static string FormatOrderId(int id) => $"SZ-{id:D5}";

    private static bool TryParseOrderId(string displayId, out int id)
    {
        id = 0;
        if (string.IsNullOrWhiteSpace(displayId)) return false;
        var raw = displayId.Trim();
        if (raw.StartsWith("SZ-", StringComparison.OrdinalIgnoreCase)) raw = raw.Substring(3);
        return int.TryParse(raw, out id);
    }

    // Collapses the 6 DB statuses down to the 4 the customer UI understands.
    private static string MapDisplayStatus(string dbStatus) => dbStatus switch
    {
        "pending" or "confirmed" or "processing" => "Processing",
        "shipped" => "In Transit",
        "delivered" => "Delivered",
        "cancelled" => "Cancelled",
        _ => "Processing",
    };

    private static string MapPaymentLabel(string method) => method switch
    {
        "credit_card" => "Credit Card",
        "debit_card" => "Debit Card",
        "paypal" => "PayPal",
        "bank_transfer" => "Bank Transfer",
        "cash_on_delivery" => "COD",
        _ => method,
    };

    // Reads the JSONB shipping_address snapshot without a dedicated DTO class —
    // a plain value tuple is enough for internal use.
    private static (string? fullName, string? phone, string? line1, string? line2, string? city, string? state, string? postalCode, string? country)
        ParseShippingAddress(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            string? Get(string key) => root.TryGetProperty(key, out var v) && v.ValueKind != JsonValueKind.Null ? v.GetString() : null;
            return (Get("fullName"), Get("phone"), Get("addressLine1"), Get("addressLine2"), Get("city"), Get("state"), Get("postalCode"), Get("country"));
        }
        catch
        {
            return (null, null, null, null, null, null, null, null);
        }
    }

    // Builds the 5-step tracking timeline (or the short cancelled variant).
    private static List<object> BuildTimeline(Order order)
    {
        var historyByStatus = order.OrderStatusHistories
            .GroupBy(h => h.Status)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(h => h.CreatedAt).First());

        if (order.Status == "cancelled")
        {
            return new List<object>
        {
            new { status = "Order Placed", date = order.CreatedAt.ToString("MMM d, yyyy – h:mm tt"), done = true },
            new
            {
                status = "Order Cancelled",
                date = historyByStatus.TryGetValue("cancelled", out var c)
                    ? c.CreatedAt.ToString("MMM d, yyyy – h:mm tt")
                    : order.UpdatedAt.ToString("MMM d, yyyy – h:mm tt"),
                done = true,
            },
        };
        }

        var steps = new[] { "pending", "confirmed", "processing", "shipped", "delivered" };
        var labels = new Dictionary<string, string>
        {
            ["pending"] = "Order Placed",
            ["confirmed"] = "Order Confirmed",
            ["processing"] = "Packed & Dispatched",
            ["shipped"] = "Out for Delivery",
            ["delivered"] = "Delivered",
        };

        var currentIndex = Array.IndexOf(steps, order.Status);
        var timeline = new List<object>();

        for (int i = 0; i < steps.Length; i++)
        {
            var key = steps[i];
            var done = i <= currentIndex;
            string date;
            if (key == "pending")
                date = order.CreatedAt.ToString("MMM d, yyyy – h:mm tt");
            else if (historyByStatus.TryGetValue(key, out var hist))
                date = hist.CreatedAt.ToString("MMM d, yyyy – h:mm tt");
            else
                date = done ? "Pending" : $"Expected {order.CreatedAt.AddDays(5):MMM d, yyyy}";

            timeline.Add(new { status = labels[key], date, done });
        }

        return timeline;
    }


}
