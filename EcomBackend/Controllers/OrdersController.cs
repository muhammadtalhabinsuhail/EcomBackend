// =============================================================================
//  Controllers/OrdersController.cs
//  NEW FILE — standalone controller so your existing AdminController.cs
//  (which I was not given) is not touched in any way. Route prefix matches
//  what adminapi.ts already expects: {VITE_API_URL}/orders -> /api/admin/orders
//
//  Thin controller: all logic lives behind IOrderService (Abstraction).
//  The controller itself never touches AppDbContext or EF entities.
// =============================================================================
using EcomBackend.Dtos;
using EcomBackend.Interfaces;
using EcomBackend.Services;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace EcomBackend.Controllers
{
    [ApiController]
    [Route("api/admin/orders")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        // constructor — add this parameter + field
        private readonly INotificationService _notificationService;
        // ...in the constructor body: _notificationService = notificationService;

        public OrdersController(IOrderService orderService, INotificationService notificationService)
        {
            _orderService = orderService;
            _notificationService = notificationService;
        }

        // GET /api/admin/orders?search=&status=&page=&pageSize=
        [HttpGet]
        public async Task<ActionResult<PagedResultDto<OrderListItemDto>>> GetAll(
            [FromQuery] string? search,
            [FromQuery] string? status,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 8)
        {
            var result = await _orderService.GetOrdersAsync(new OrderQueryDto
            {
                Search = search,
                Status = status,
                Page = page,
                PageSize = pageSize,
            });
            return Ok(result);
        }

        // GET /api/admin/orders/SZ-00312
        [HttpGet("{id}")]
        public async Task<ActionResult<OrderDetailDto>> GetById(string id)
        {
            var order = await _orderService.GetOrderByDisplayIdAsync(id);
            if (order is null) return NotFound(new { message = $"Order '{id}' was not found." });
            return Ok(order);
        }

        // PATCH /api/admin/orders/SZ-00312/status   { "status": "confirmed", "note": "..." }
        [HttpPatch("{id}/status")]
        public async Task<ActionResult<OrderDetailDto>> UpdateStatus(string id, [FromBody] UpdateOrderStatusRequestDto body)
        {
            if (body is null || string.IsNullOrWhiteSpace(body.Status))
                return BadRequest(new { message = "Status is required." });

            try
            {
                // TODO: once admin auth/JWT is wired up, pass the real admin id
                // from the authenticated user's claims instead of null.
                int? changedByAdminId = null;

                var updated = await _orderService.UpdateOrderStatusAsync(id, body.Status, body.Note, changedByAdminId);
                if (updated is null) return NotFound(new { message = $"Order '{id}' was not found." });

                int? orderRefId = int.TryParse(id.Replace("SZ-", "").TrimStart('0'), out var parsed) ? parsed : null;

                await _notificationService.NotifyAsync(
                    "order",
                    $"Order #{id} — {body.Status}",
                    $"Order #{id} status changed to '{body.Status}'" + (string.IsNullOrWhiteSpace(body.Note) ? "." : $" — {body.Note}"),
                    "order",
                    orderRefId);// adjust if OrderDetailDto's numeric id field is named differently

                return Ok(updated);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }




    }
}
