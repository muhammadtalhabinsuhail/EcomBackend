using System.Threading.Tasks;
using EcomBackend.DTOs;

namespace EcomBackend.Interfaces
{
    /// <summary>
    /// ABSTRACTION: AdminController talks to customers only through this contract.
    /// It never sees EF Core, the AppDbContext, or how tiers/aggregates are computed —
    /// that is an implementation detail hidden behind CustomerService.
    /// </summary>
    public interface IAdminCustomerService
    {
        /// <summary>Paged, searchable, filterable customer list for Customers.tsx.</summary>
        Task<CustomerPagedResult<CustomerListItemDto>> GetAllAsync(
            string? search,
            string? status,
            int page,
            int pageSize);

        /// <summary>Full profile + recent orders for CustomerDetail.tsx. Null if the id doesn't exist.</summary>
        Task<CustomerDetailDto?> GetByIdAsync(int id);
    }
}