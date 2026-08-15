using System.Threading.Tasks;
using EcomBackend.Auth.DTOs;

namespace EcomBackend.Auth.Services.Interfaces
{
    /// <summary>
    /// PILLAR: ABSTRACTION
    /// AuthController depends only on this interface (constructor-injected), never on the
    /// concrete AuthService. Swapping the implementation - for tests, or a future rewrite -
    /// never requires touching the controller.
    /// </summary>
    public interface IAuthService
    {
        // Customer
        Task<AuthResultDto> RegisterCustomerAsync(CustomerRegisterDto dto);
        Task<AuthResultDto> LoginCustomerAsync(LoginDto dto);
        Task<AuthResultDto> GetCustomerProfileAsync(int userId);
        Task<AuthResultDto> UpdateCustomerProfileAsync(int userId, UpdateProfileDto dto);
        Task<AuthResultDto> ChangeCustomerPasswordAsync(int userId, ChangePasswordDto dto);

        // Admin
        Task<AuthResultDto> LoginAdminAsync(LoginDto dto);
        Task<AuthResultDto> GetAdminProfileAsync(int adminId);
        Task<AuthResultDto> UpdateAdminProfileAsync(int adminId, UpdateProfileDto dto);

        // Admin managing customers
        Task<AuthResultDto> GetAllCustomersAsync();
        Task<AuthResultDto> DeactivateCustomerAsync(int userId);

        // Super-admin managing the admin team (this is how new admins are created -
        // there is no public admin-registration endpoint, by design)
        Task<AuthResultDto> GetAdminTeamAsync();
        Task<AuthResultDto> CreateAdminAsync(CreateAdminDto dto);
        Task<AuthResultDto> UpdateAdminAsync(int adminId, UpdateAdminDto dto);
        Task<AuthResultDto> DeactivateAdminAsync(int adminId, int requestingAdminId);

        // Shared password recovery
        Task<AuthResultDto> ForgotPasswordAsync(ForgotPasswordDto dto);
        Task<AuthResultDto> ResetPasswordAsync(ResetPasswordDto dto);

        public Task<AuthResultDto> ChangeAdminPasswordAsync(int adminId, ChangePasswordDto dto);
    }
}
