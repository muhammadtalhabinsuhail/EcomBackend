// =============================================================================
//  Interfaces/IOrderService.cs
//  NEW FILE — Abstraction pillar: the controller only ever talks to this
//  interface, never to OrderService or AppDbContext directly. This is what
//  makes the controller unit-testable and swappable (e.g. mock in tests).
// =============================================================================
using System.Threading.Tasks;
using EcomBackend.Dtos;

namespace EcomBackend.Interfaces
{
    public interface IOrderService
    {
        Task<PagedResultDto<OrderListItemDto>> GetOrdersAsync(OrderQueryDto query);

        Task<OrderDetailDto?> GetOrderByDisplayIdAsync(string displayId);

        // Polymorphism (compile-time / overloading): callers who don't need
        // to record a note or an acting admin can use the short overload.
        Task<OrderDetailDto?> UpdateOrderStatusAsync(string displayId, string newStatus);

        Task<OrderDetailDto?> UpdateOrderStatusAsync(string displayId, string newStatus, string? note, int? changedByAdminId);
    }
}
