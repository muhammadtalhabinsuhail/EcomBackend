using System;

namespace EcomBackend.Auth.DTOs
{
    // ---------- Customer ----------

    public record CustomerRegisterDto(
        string FirstName,
        string LastName,
        string Email,
        string Phone,
        string Password,
        string ConfirmPassword);

    public record UpdateProfileDto(string? FirstName, string? LastName, string? Phone, string? Email);

    public record ChangePasswordDto(string CurrentPassword, string NewPassword, string ConfirmPassword);

    // ---------- Shared login ----------

    public record LoginDto(string Email, string Password);

    // ---------- Forgot / reset password ----------

    // AccountType must be "Customer" or "Admin" - the frontend sets it automatically
    // depending on which page (customer or admin) the request came from.
    public record ForgotPasswordDto(string Email, string AccountType);

    public record ResetPasswordDto(
        string AccountType,
        string Token,
        string Email,
        string NewPassword,
        string ConfirmPassword);

    // ---------- Admin team management (super_admin only) ----------

    public record CreateAdminDto(
        string FirstName,
        string LastName,
        string Email,
        string Phone,
        string Password,
        string Role); // "manager" | "super_admin"

    public record UpdateAdminDto(string? FirstName, string? LastName, string? Phone, string? Role, string? Status);

    // ---------- Response shapes ----------

    public record AccountDto(
        int Id,
        string FullName,
        string Email,
        string? Phone,
        string? AvatarUrl,
        string AccountType,
        string Status,
        DateTime CreatedAt);

    public record AdminAccountDto(
        int Id,
        string FullName,
        string Email,
        string? Phone,
        string AccountType,
        string AdminRole,
        string Status,
        DateTime? LastLoginAt,
        DateTime CreatedAt);

    // Generic envelope every AuthController action returns.
    // Data holds an AccountDto / AdminAccountDto / list of either, or null.
    public record AuthResultDto(bool Success, string Message, string? Token = null, object? Data = null);




    public record ShippingAddressDto(
    string FirstName, string LastName, string Phone, string Address,
    string City, string State, string Zip, string Country);

    public record PlaceOrderDto(ShippingAddressDto ShippingAddress);

    public record OrderStatusDto(int Id, string Status, string PaymentStatus, DateTime CreatedAt, decimal TotalAmount);

    public record PlaceOrderResultDto(int OrderId);
}
