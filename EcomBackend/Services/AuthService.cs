using System;
using System.Linq;
using System.Threading.Tasks;
using EcomBackend.Auth.Domain;
using EcomBackend.Auth.DTOs;
using EcomBackend.Auth.Services.Interfaces;
using EcomBackend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EcomBackend.Auth.Services
{
    /// <summary>
    /// PILLAR: ABSTRACTION + ENCAPSULATION
    /// The single place that knows HOW authentication actually works. It depends only on
    /// interfaces (IPasswordHasher, ITokenService, IEmailService) and your existing
    /// AppDbContext - never on any other layer reaching in and doing this logic itself.
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        private readonly IPasswordHasher _hasher;
        private readonly ITokenService _tokenService;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _config;

        private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromMinutes(30);

        public AuthService(
            AppDbContext db,
            IPasswordHasher hasher,
            ITokenService tokenService,
            IEmailService emailService,
            IConfiguration config)
        {
            _db = db;
            _hasher = hasher;
            _tokenService = tokenService;
            _emailService = emailService;
            _config = config;
        }

        // ============================== CUSTOMER ==============================

        public async Task<AuthResultDto> RegisterCustomerAsync(CustomerRegisterDto dto)
        {
            if (dto.Password != dto.ConfirmPassword)
                return new AuthResultDto(false, "Passwords do not match");

            if (await _db.Users.AnyAsync(u => u.Email == dto.Email))
                return new AuthResultDto(false, "An account with this email already exists");

            var now = DateTime.UtcNow;
            var user = new User
            {
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                Email = dto.Email,
                Phone = dto.Phone,
                PasswordHash = _hasher.Hash(dto.Password),
                Status = "active",
                EmailVerified = false,
                CreatedAt = now,
                UpdatedAt = now
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            var token = _tokenService.GenerateJwtToken(new CustomerPrincipal(user));
            return new AuthResultDto(true, "Account created successfully", token, ToAccountDto(user));
        }

        public async Task<AuthResultDto> LoginCustomerAsync(LoginDto dto)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);

            if (user is null || !_hasher.Verify(dto.Password, user.PasswordHash))
                return new AuthResultDto(false, "Invalid email or password");

            if (!user.IsActive) // polymorphic-ready check, defined once on the entity
                return new AuthResultDto(false, "Your account is inactive. Please contact support.");

            var token = _tokenService.GenerateJwtToken(new CustomerPrincipal(user));
            return new AuthResultDto(true, "Login successful", token, ToAccountDto(user));
        }

        public async Task<AuthResultDto> GetCustomerProfileAsync(int userId)
        {
            var user = await _db.Users.FindAsync(userId);
            return user is null
                ? new AuthResultDto(false, "Account not found")
                : new AuthResultDto(true, "OK", Data: ToAccountDto(user));
        }

        public async Task<AuthResultDto> UpdateCustomerProfileAsync(int userId, UpdateProfileDto dto)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user is null) return new AuthResultDto(false, "Account not found");

            if (!string.IsNullOrWhiteSpace(dto.FirstName)) user.FirstName = dto.FirstName;
            if (!string.IsNullOrWhiteSpace(dto.LastName)) user.LastName = dto.LastName;
            if (dto.Phone is not null) user.Phone = dto.Phone;

            if (!string.IsNullOrWhiteSpace(dto.Email) && dto.Email != user.Email)
            {
                if (await _db.Users.AnyAsync(u => u.Id != userId && u.Email == dto.Email))
                    return new AuthResultDto(false, "That email is already in use by another account");

                user.Email = dto.Email;
                // Changing the email invalidates the previous verification, matching
                // the EmailVerified/EmailVerifiedAt fields already on the User table.
                user.EmailVerified = false;
                user.EmailVerifiedAt = null;
            }

            user.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return new AuthResultDto(true, "Profile updated", Data: ToAccountDto(user));
        }

        public async Task<AuthResultDto> ChangeCustomerPasswordAsync(int userId, ChangePasswordDto dto)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user is null) return new AuthResultDto(false, "Account not found");

            if (!_hasher.Verify(dto.CurrentPassword, user.PasswordHash))
                return new AuthResultDto(false, "Current password is incorrect");

            if (dto.NewPassword != dto.ConfirmPassword)
                return new AuthResultDto(false, "New passwords do not match");

            if (dto.NewPassword.Length < 8)
                return new AuthResultDto(false, "New password must be at least 8 characters");

            if (_hasher.Verify(dto.NewPassword, user.PasswordHash))
                return new AuthResultDto(false, "New password must differ from your current password");

            user.PasswordHash = _hasher.Hash(dto.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return new AuthResultDto(true, "Password changed successfully");
        }

        // ============================== ADMIN ==============================

        public async Task<AuthResultDto> LoginAdminAsync(LoginDto dto)
        {
            var admin = await _db.AdminUsers.FirstOrDefaultAsync(a => a.Email == dto.Email);

            if (admin is null || !_hasher.Verify(dto.Password, admin.PasswordHash))
                return new AuthResultDto(false, "Invalid email or password");

            if (!admin.IsActive)
                return new AuthResultDto(false, "Your admin account is inactive.");

            admin.LastLoginAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            var token = _tokenService.GenerateJwtToken(new AdminPrincipal(admin));
            return new AuthResultDto(true, "Welcome back, Admin!", token, ToAdminDto(admin));
        }

        public async Task<AuthResultDto> GetAdminProfileAsync(int adminId)
        {
            var admin = await _db.AdminUsers.FindAsync(adminId);
            return admin is null
                ? new AuthResultDto(false, "Account not found")
                : new AuthResultDto(true, "OK", Data: ToAdminDto(admin));
        }

        public async Task<AuthResultDto> UpdateAdminProfileAsync(int adminId, UpdateProfileDto dto)
        {
            var admin = await _db.AdminUsers.FindAsync(adminId);
            if (admin is null) return new AuthResultDto(false, "Account not found");

            if (!string.IsNullOrWhiteSpace(dto.FirstName)) admin.FirstName = dto.FirstName;
            if (!string.IsNullOrWhiteSpace(dto.LastName)) admin.LastName = dto.LastName;
            if (dto.Phone is not null) admin.Phone = dto.Phone;
            admin.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return new AuthResultDto(true, "Profile updated", Data: ToAdminDto(admin));
        }

        // ==================== ADMIN MANAGING CUSTOMERS ====================

        public async Task<AuthResultDto> GetAllCustomersAsync()
        {
            // Materialize the entities first, THEN map with ToAccountDto - EF Core cannot
            // translate a custom C# method call inside a LINQ-to-Entities Select().
            var users = await _db.Users
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            var customers = users.Select(ToAccountDto).ToList();
            return new AuthResultDto(true, "OK", Data: customers);
        }

        public async Task<AuthResultDto> DeactivateCustomerAsync(int userId)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user is null) return new AuthResultDto(false, "Account not found");

            // Soft delete: Orders/Reviews/Wishlist rows have FKs into Users, so we deactivate
            // rather than hard-delete, preserving referential integrity and order history.
            user.Status = "inactive";
            user.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return new AuthResultDto(true, "Customer account deactivated");
        }

        // ================ SUPER-ADMIN MANAGING THE ADMIN TEAM ================
        // There is no public "admin/register" endpoint. New admin/manager accounts are only
        // ever created here, by an already-authenticated super_admin.

        public async Task<AuthResultDto> GetAdminTeamAsync()
        {
            var admins = await _db.AdminUsers
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            var team = admins.Select(ToAdminDto).ToList();
            return new AuthResultDto(true, "OK", Data: team);
        }

        public async Task<AuthResultDto> CreateAdminAsync(CreateAdminDto dto)
        {
            if (await _db.AdminUsers.AnyAsync(a => a.Email == dto.Email))
                return new AuthResultDto(false, "An admin with this email already exists");

            var now = DateTime.UtcNow;
            var admin = new AdminUser
            {
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                Email = dto.Email,
                Phone = dto.Phone,
                PasswordHash = _hasher.Hash(dto.Password),
                Role = string.IsNullOrWhiteSpace(dto.Role) ? "manager" : dto.Role,
                Status = "active",
                CreatedAt = now,
                UpdatedAt = now
            };

            _db.AdminUsers.Add(admin);
            await _db.SaveChangesAsync();

            return new AuthResultDto(true, "Admin account created", Data: ToAdminDto(admin));
        }

        public async Task<AuthResultDto> UpdateAdminAsync(int adminId, UpdateAdminDto dto)
        {
            var admin = await _db.AdminUsers.FindAsync(adminId);
            if (admin is null) return new AuthResultDto(false, "Account not found");

            if (!string.IsNullOrWhiteSpace(dto.FirstName)) admin.FirstName = dto.FirstName;
            if (!string.IsNullOrWhiteSpace(dto.LastName)) admin.LastName = dto.LastName;
            if (dto.Phone is not null) admin.Phone = dto.Phone;
            if (!string.IsNullOrWhiteSpace(dto.Role)) admin.Role = dto.Role;
            if (!string.IsNullOrWhiteSpace(dto.Status)) admin.Status = dto.Status;
            admin.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return new AuthResultDto(true, "Admin account updated", Data: ToAdminDto(admin));
        }

        public async Task<AuthResultDto> DeactivateAdminAsync(int adminId, int requestingAdminId)
        {
            if (adminId == requestingAdminId)
                return new AuthResultDto(false, "You cannot deactivate your own account");

            var admin = await _db.AdminUsers.FindAsync(adminId);
            if (admin is null) return new AuthResultDto(false, "Account not found");

            admin.Status = "inactive";
            admin.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return new AuthResultDto(true, "Admin account deactivated");
        }

        // ==================== SHARED PASSWORD RECOVERY ====================

        public async Task<AuthResultDto> ForgotPasswordAsync(ForgotPasswordDto dto)
        {
            // Same generic message regardless of outcome, so the API never reveals
            // whether a given email exists.
            var generic = new AuthResultDto(true, "If an account exists with this email, a reset link has been sent");

            if (dto.AccountType == "Admin")
            {
                var admin = await _db.AdminUsers.FirstOrDefaultAsync(a => a.Email == dto.Email);
                if (admin is null) return generic;

                var token = _tokenService.GeneratePasswordResetToken();
                _db.AdminPasswordResets.Add(new AdminPasswordReset
                {
                    AdminId = admin.Id,
                    Token = token,
                    ExpiresAt = DateTime.UtcNow.Add(ResetTokenLifetime),
                    CreatedAt = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();

                var link = BuildResetLink("Admin", token, admin.Email);
                await _emailService.SendPasswordResetEmailAsync(admin.Email, admin.DisplayName, link);
            }
            else
            {
                var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
                if (user is null) return generic;

                var token = _tokenService.GeneratePasswordResetToken();
                _db.UserPasswordResets.Add(new UserPasswordReset
                {
                    UserId = user.Id,
                    Token = token,
                    ExpiresAt = DateTime.UtcNow.Add(ResetTokenLifetime),
                    CreatedAt = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();

                var link = BuildResetLink("Customer", token, user.Email);
                await _emailService.SendPasswordResetEmailAsync(user.Email, user.DisplayName, link);
            }

            return generic;
        }

        public async Task<AuthResultDto> ResetPasswordAsync(ResetPasswordDto dto)
        {
            if (dto.NewPassword != dto.ConfirmPassword)
                return new AuthResultDto(false, "Passwords do not match");

            var newHash = _hasher.Hash(dto.NewPassword);
            var now = DateTime.UtcNow;

            if (dto.AccountType == "Admin")
            {
                var admin = await _db.AdminUsers.FirstOrDefaultAsync(a => a.Email == dto.Email);
                var reset = admin is null ? null : await _db.AdminPasswordResets
                    .Where(r => r.AdminId == admin.Id && r.Token == dto.Token && r.UsedAt == null && r.ExpiresAt > now)
                    .OrderByDescending(r => r.CreatedAt)
                    .FirstOrDefaultAsync();

                if (admin is null || reset is null)
                    return new AuthResultDto(false, "This reset link is invalid or has expired");

                admin.PasswordHash = newHash;
                admin.UpdatedAt = now;
                reset.UsedAt = now;
            }
            else
            {
                var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
                var reset = user is null ? null : await _db.UserPasswordResets
                    .Where(r => r.UserId == user.Id && r.Token == dto.Token && r.UsedAt == null && r.ExpiresAt > now)
                    .OrderByDescending(r => r.CreatedAt)
                    .FirstOrDefaultAsync();

                if (user is null || reset is null)
                    return new AuthResultDto(false, "This reset link is invalid or has expired");

                user.PasswordHash = newHash;
                user.UpdatedAt = now;
                reset.UsedAt = now;
            }

            await _db.SaveChangesAsync();
            return new AuthResultDto(true, "Password reset successfully");
        }

        // ============================== HELPERS ==============================

        private string BuildResetLink(string accountType, string token, string email)
        {
            var baseUrl = accountType == "Admin" ? _config["Frontend:AdminUrl"] : _config["Frontend:CustomerUrl"];
            return $"{baseUrl}/reset-password?type={accountType.ToLower()}&token={token}&email={Uri.EscapeDataString(email)}";
        }


        // Service method - same pattern as your ChangeCustomerPasswordAsync, just against
        // AdminUsers instead of Users. Add to whichever service class owns admin auth
        // (e.g. AdminAuthService), alongside your existing _db and _hasher fields.

        public async Task<AuthResultDto> ChangeAdminPasswordAsync(int adminId, ChangePasswordDto dto)
        {
            var admin = await _db.AdminUsers.FindAsync(adminId);
            if (admin is null) return new AuthResultDto(false, "Account not found");

            if (!_hasher.Verify(dto.CurrentPassword, admin.PasswordHash))
                return new AuthResultDto(false, "Current password is incorrect");

            if (dto.NewPassword != dto.ConfirmPassword)
                return new AuthResultDto(false, "New passwords do not match");

            if (dto.NewPassword.Length < 8)
                return new AuthResultDto(false, "New password must be at least 8 characters");

            if (_hasher.Verify(dto.NewPassword, admin.PasswordHash))
                return new AuthResultDto(false, "New password must differ from your current password");

            admin.PasswordHash = _hasher.Hash(dto.NewPassword);
            admin.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return new AuthResultDto(true, "Password changed successfully");
        }

        private static AccountDto ToAccountDto(User u) =>
            new(u.Id, u.DisplayName, u.Email, u.Phone, u.AvatarUrl, u.GetAccountType(), u.Status, u.CreatedAt);

        private static AdminAccountDto ToAdminDto(AdminUser a) =>
            new(a.Id, a.DisplayName, a.Email, a.Phone, a.GetAccountType(), a.Role, a.Status, a.LastLoginAt, a.CreatedAt);
    }
}
