using System;
using System.Collections.Generic;

namespace EcomBackend.Auth.DTOs
{
    // Generic envelope for CustomerController actions - kept separate from AuthResultDto
    // since this module isn't authentication, it's post-login account self-service.
    public record CustomerResultDto(bool Success, string Message, object? Data = null);

    // ---------- Address (1:1 with User per your schema - see README) ----------

    public record AddressDto(
        int Id,
        string Label,
        string AddressType,
        string FullName,
        string? Phone,
        string AddressLine1,
        string? AddressLine2,
        string City,
        string State,
        string PostalCode,
        string Country);

    public record UpsertAddressDto(
        string Label,
        string AddressType,
        string FullName,
        string Phone,
        string AddressLine1,
        string? AddressLine2,
        string City,
        string State,
        string PostalCode,
        string Country);

    // ---------- Dashboard ----------

    public record RecentOrderDto(
        int Id,
        string Status,
        decimal TotalAmount,
        int ItemCount,
        string? ThumbnailUrl,
        DateTime CreatedAt);

    public record TierDto(string TierName, string? ColorClass);

    public record DashboardSummaryDto(
        string FullName,
        string Email,
        string? AvatarUrl,
        DateTime MemberSince,
        int TotalOrders,
        decimal TotalSpent,
        int WishlistCount,
        int ReviewCount,
        TierDto? Tier,
        List<RecentOrderDto> RecentOrders);

    // ---------- Avatar ----------

    public record AvatarResultDto(string AvatarUrl);
}
