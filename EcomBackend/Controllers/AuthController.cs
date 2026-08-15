using EcomBackend.Auth.DTOs;
using EcomBackend.Auth.Services.Interfaces;
using EcomBackend.Models;
using EcomBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.Scripting;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Threading.Tasks;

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
        private readonly INotificationService _notificationService;
        private readonly AppDbContext _db;
        private readonly IPasswordHasher _hasher;

        public AuthController(IAuthService authService, INotificationService notificationService, AppDbContext db, IPasswordHasher hasher)
        {
            _authService = authService;
            _notificationService = notificationService;
            _db = db;
             _hasher = hasher;
        }

        // ============================== CUSTOMER ==============================

        // POST api/auth/customer/register
        [HttpPost("customer/register")]
        public async Task<IActionResult> RegisterCustomer([FromBody] CustomerRegisterDto dto)
        {
            var result = await _authService.RegisterCustomerAsync(dto);

            if (result.Success)
            {
                await _notificationService.NotifyAsync(
                    "customer",
                    "New Customer Registered",
                    $"{dto.FirstName} {dto.LastName} ({dto.Email}) just created an account.",
                    "customer",
                    null); // set this to the new user's id if AuthResultDto exposes one — check its actual fields
            }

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




       
        [HttpGet("admin/me")]
        public async Task<IActionResult> GetAdminMe()
        {
            try
            {
                var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
                var admin = await _db.AdminUsers.FindAsync(adminId);
                if (admin == null)
                    return NotFound(new { success = false, message = "Admin not found.", data = (object?)null });

                var isSuperAdmin = string.Equals(admin.Role, "super_admin", StringComparison.OrdinalIgnoreCase);

                var permissions = isSuperAdmin
                    ? new[]
                    {
                "Full Product Management (incl. delete)",
                "Manage Inventory",
                "Full Order Management (incl. refunds)",
                "View & Manage Customers",
                "Manage Categories",
                "View Full Reports & Analytics",
                "Manage Admin Accounts & Roles",
                    }
                    : new[]
                    {
                "View & Edit Products (no delete)",
                "Manage Inventory",
                "Process & Update Orders (no refunds)",
                "View Customers & their Orders",
                "View Categories",
                "View Limited Reports",
                "Receive Operational Notifications",
                    };

                return Ok(new
                {
                    success = true,
                    message = (string?)null,
                    data = new
                    {
                        id = admin.Id,
                        firstName = admin.FirstName,
                        lastName = admin.LastName,
                        fullName = $"{admin.FirstName} {admin.LastName}",
                        email = admin.Email,
                        phone = admin.Phone,
                        avatarUrl = admin.AvatarUrl,
                        role = admin.Role,                                   // "super_admin" | "manager"
                        roleLabel = isSuperAdmin ? "Super Admin" : "Store Manager",
                        status = admin.Status,                                // "active" | "inactive"
                        joined = admin.CreatedAt,
                        lastLoginAt = admin.LastLoginAt,
                        permissions
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Unexpected error: " + ex.Message, data = (object?)null });
            }
        }





        [HttpPut("admin/update-profile")]
        public async Task<IActionResult> UpdateAdminProfile([FromBody] UpdateAdminProfileRequest request)
        {
            try
            {
                var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
                var admin = await _db.AdminUsers.FindAsync(adminId);
                if (admin == null)
                    return NotFound(new { success = false, message = "Admin not found.", data = (object?)null });

                if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName) || string.IsNullOrWhiteSpace(request.Email))
                    return BadRequest(new { success = false, message = "First name, last name and email are required.", data = (object?)null });

                // Email must stay unique across admins
                var emailTaken = await _db.AdminUsers.AnyAsync(a => a.Id != adminId && a.Email == request.Email);
                if (emailTaken)
                    return BadRequest(new { success = false, message = "That email is already used by another admin account.", data = (object?)null });

                admin.FirstName = request.FirstName.Trim();
                admin.LastName = request.LastName.Trim();
                admin.Email = request.Email.Trim();
                admin.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
                admin.AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl) ? admin.AvatarUrl : request.AvatarUrl.Trim();
                admin.UpdatedAt = DateTime.UtcNow;

                await _db.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Profile updated successfully.",
                    data = new
                    {
                        id = admin.Id,
                        firstName = admin.FirstName,
                        lastName = admin.LastName,
                        fullName = $"{admin.FirstName} {admin.LastName}",
                        email = admin.Email,
                        phone = admin.Phone,
                        avatarUrl = admin.AvatarUrl
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Unexpected error: " + ex.Message, data = (object?)null });
            }
        }

        // ── POST /api/auth/admin/change-password ───────────────────────────────────

        //[HttpPost("admin/change-password")]
        //public async Task<IActionResult> ChangeAdminPassword([FromBody] ChangeAdminPasswordRequest request)
        //{
        //    try
        //    {
        //        var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        //        var admin = await _db.AdminUsers.FindAsync(adminId);
        //        if (admin == null)
        //            return NotFound(new { success = false, message = "Admin not found.", data = (object?)null });

        //        if (string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
        //            return BadRequest(new { success = false, message = "Current and new password are required.", data = (object?)null });

        //        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, admin.PasswordHash))
        //            return BadRequest(new { success = false, message = "Current password is incorrect.", data = (object?)null });

        //        if (request.NewPassword.Length < 8)
        //            return BadRequest(new { success = false, message = "New password must be at least 8 characters.", data = (object?)null });

        //        if (request.CurrentPassword == request.NewPassword)
        //            return BadRequest(new { success = false, message = "New password must differ from the current password.", data = (object?)null });

        //        admin.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, 11);
        //        admin.UpdatedAt = DateTime.UtcNow;
        //        await _db.SaveChangesAsync();

        //        return Ok(new { success = true, message = "Password updated successfully.", data = (object?)null });
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { success = false, message = "Unexpected error: " + ex.Message, data = (object?)null });
        //    }
        //}

        // ── Tiny request-shape classes (JSON body binding only) ─────────────────────



        [HttpPost("admin/change-password")]
        public async Task<IActionResult> ChangeAdminPassword([FromBody] ChangePasswordDto dto)
        {
            var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            var result = await _authService.ChangeAdminPasswordAsync(adminId, dto);
            return result.Success ? Ok(result) : BadRequest(result);
        }
        //public async Task<AuthResultDto> ChangeAdminPasswordAsync(int adminId, ChangePasswordDto dto)
        //{
        //    var admin = await _db.AdminUsers.FindAsync(adminId);
        //    if (admin is null) return new AuthResultDto(false, "Account not found");

        //    if (!_hasher.Verify(dto.CurrentPassword, admin.PasswordHash))
        //        return new AuthResultDto(false, "Current password is incorrect");

        //    if (dto.NewPassword != dto.ConfirmPassword)
        //        return new AuthResultDto(false, "New passwords do not match");

        //    if (dto.NewPassword.Length < 8)
        //        return new AuthResultDto(false, "New password must be at least 8 characters");

        //    if (_hasher.Verify(dto.NewPassword, admin.PasswordHash))
        //        return new AuthResultDto(false, "New password must differ from your current password");

        //    admin.PasswordHash = _hasher.Hash(dto.NewPassword);
        //    admin.UpdatedAt = DateTime.UtcNow;
        //    await _db.SaveChangesAsync();

        //    return new AuthResultDto(true, "Password changed successfully");
        //}

        public class UpdateAdminProfileRequest
        {
            public string FirstName { get; set; } = null!;
            public string LastName { get; set; } = null!;
            public string Email { get; set; } = null!;
            public string? Phone { get; set; }
            public string? AvatarUrl { get; set; }
        }

        public class ChangeAdminPasswordRequest
        {
            public string CurrentPassword { get; set; } = null!;
            public string NewPassword { get; set; } = null!;
        }


    }
}
