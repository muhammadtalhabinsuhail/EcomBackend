using System.Threading.Tasks;
using EcomBackend.Auth.DTOs;
using Microsoft.AspNetCore.Http;

namespace EcomBackend.Auth.Services.Interfaces
{
    public interface ICustomerService
    {
        Task<CustomerResultDto> GetDashboardSummaryAsync(int userId);

        Task<CustomerResultDto> GetAddressAsync(int userId);
        Task<CustomerResultDto> UpsertAddressAsync(int userId, UpsertAddressDto dto);
        Task<CustomerResultDto> DeleteAddressAsync(int userId);

        Task<CustomerResultDto> UpdateAvatarAsync(int userId, IFormFile file);


        Task<CustomerResultDto> GetOrderStatusAsync(int userId, int orderId);

    }
}
