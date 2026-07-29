using System.Security.Claims;
using System.Threading.Tasks;
using EcomBackend.Auth.DTOs;
using EcomBackend.Auth.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcomBackend.Auth.Controllers
{
    /// <summary>
    /// One controller, every auth endpoint. AuthController itself contains ZERO business
    /// logic - it only translates HTTP <-> IAuthService calls. All the real work (and all
    /// four OOP pillars) lives in the Services/Domain/Contracts/Models layers behind it.
    /// </summary>
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        // ============================== CUSTOMER ==============================

        // POST api/auth/customer/register
        [HttpPost("customer/register")]
        public async Task<IActionResult> RegisterCustomer([FromBody] CustomerRegisterDto dto)
        {
            var result = await _authService.RegisterCustomerAsync(dto);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        // POST api/auth/customer/login
        // Deliberately calls LoginCustomerAsync only - a row that exists in AdminUsers
        // can never authenticate here, and vice versa in the admin endpoint below.
        [HttpPost("customer/login")]
        public async Task<IActionResult> LoginCustomer([FromBody] LoginDto dto)
        {
            var result = await _authService.LoginCustomerAsync(dto);
            return result.Success ? Ok(result) : Unauthorized(result);
        }

        // GET api/auth/customer/profile
        [Authorize(Roles = "Customer")]
        [HttpGet("customer/profile")]
        public async Task<IActionResult> GetCustomerProfile()
        {
            var result = await _authService.GetCustomerProfileAsync(CurrentUserId());
            return result.Success ? Ok(result) : NotFound(result);
        }

        // PUT api/auth/customer/profile
        [Authorize(Roles = "Customer")]
        [HttpPut("customer/profile")]
        public async Task<IActionResult> UpdateCustomerProfile([FromBody] UpdateProfileDto dto)
        {
            var result = await _authService.UpdateCustomerProfileAsync(CurrentUserId(), dto);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        // PUT api/auth/customer/change-password
        [Authorize(Roles = "Customer")]
        [HttpPut("customer/change-password")]
        public async Task<IActionResult> ChangeCustomerPassword([FromBody] ChangePasswordDto dto)
        {
            var result = await _authService.ChangeCustomerPasswordAsync(CurrentUserId(), dto);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        // ============================== ADMIN ==============================

        // POST api/auth/admin/login
        [HttpPost("admin/login")]
        public async Task<IActionResult> LoginAdmin([FromBody] LoginDto dto)
        {
            var result = await _authService.LoginAdminAsync(dto);
            return result.Success ? Ok(result) : Unauthorized(result);
        }

        // GET api/auth/admin/profile
        [Authorize(Roles = "Admin")]
        [HttpGet("admin/profile")]
        public async Task<IActionResult> GetAdminProfile()
        {
            var result = await _authService.GetAdminProfileAsync(CurrentUserId());
            return result.Success ? Ok(result) : NotFound(result);
        }

        // PUT api/auth/admin/profile
        [Authorize(Roles = "Admin")]
        [HttpPut("admin/profile")]
        public async Task<IActionResult> UpdateAdminProfile([FromBody] UpdateProfileDto dto)
        {
            var result = await _authService.UpdateAdminProfileAsync(CurrentUserId(), dto);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        // ==================== ADMIN MANAGING CUSTOMERS ====================

        // GET api/auth/admin/customers
        [Authorize(Roles = "Admin")]
        [HttpGet("admin/customers")]
        public async Task<IActionResult> GetAllCustomers()
        {
            var result = await _authService.GetAllCustomersAsync();
            return Ok(result);
        }

        // DELETE api/auth/admin/customers/5
        [Authorize(Roles = "Admin")]
        [HttpDelete("admin/customers/{id:int}")]
        public async Task<IActionResult> DeactivateCustomer(int id)
        {
            var result = await _authService.DeactivateCustomerAsync(id);
            return result.Success ? Ok(result) : NotFound(result);
        }

        // ================ SUPER-ADMIN MANAGING THE ADMIN TEAM ================
        // No public "admin/register" route exists anywhere in this controller.
        // These four endpoints are the ONLY way another admin account gets created,
        // and only a logged-in super_admin may call them.

        // GET api/auth/admin/team
        [Authorize(Roles = "Admin")]
        [HttpGet("admin/team")]
        public async Task<IActionResult> GetAdminTeam()
        {
            if (!IsSuperAdmin()) return Forbid();
            var result = await _authService.GetAdminTeamAsync();
            return Ok(result);
        }

        // POST api/auth/admin/team
        [Authorize(Roles = "Admin")]
        [HttpPost("admin/team")]
        public async Task<IActionResult> CreateAdmin([FromBody] CreateAdminDto dto)
        {
            if (!IsSuperAdmin()) return Forbid();
            var result = await _authService.CreateAdminAsync(dto);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        // PUT api/auth/admin/team/5
        [Authorize(Roles = "Admin")]
        [HttpPut("admin/team/{id:int}")]
        public async Task<IActionResult> UpdateAdmin(int id, [FromBody] UpdateAdminDto dto)
        {
            if (!IsSuperAdmin()) return Forbid();
            var result = await _authService.UpdateAdminAsync(id, dto);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        // DELETE api/auth/admin/team/5
        [Authorize(Roles = "Admin")]
        [HttpDelete("admin/team/{id:int}")]
        public async Task<IActionResult> DeactivateAdmin(int id)
        {
            if (!IsSuperAdmin()) return Forbid();
            var result = await _authService.DeactivateAdminAsync(id, CurrentUserId());
            return result.Success ? Ok(result) : BadRequest(result);
        }

        // ==================== SHARED PASSWORD RECOVERY ====================

        // POST api/auth/forgot-password   body: { email, accountType: "Customer" | "Admin" }
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
        {
            var result = await _authService.ForgotPasswordAsync(dto);
            return Ok(result);
        }

        // POST api/auth/reset-password
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
        {
            var result = await _authService.ResetPasswordAsync(dto);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        // ==================== SESSION ====================

        // GET api/auth/me - works for either role, returns whichever profile shape applies
        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            var role = User.FindFirstValue(ClaimTypes.Role);
            var result = role == "Admin"
                ? await _authService.GetAdminProfileAsync(CurrentUserId())
                : await _authService.GetCustomerProfileAsync(CurrentUserId());

            return result.Success ? Ok(result) : Unauthorized(result);
        }

        // POST api/auth/logout - JWTs are stateless, so this is a no-op kept for symmetry
        // (e.g. a future token-blacklist, or simply for the frontend to call consistently).
        [Authorize]
        [HttpPost("logout")]
        public IActionResult Logout() => Ok(new AuthResultDto(true, "Logged out"));

        // ============================== HELPERS ==============================

        private int CurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private bool IsSuperAdmin() => User.FindFirstValue("adminRole") == "super_admin";
    }
}
