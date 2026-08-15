using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using EcomBackend.Auth.DTOs;
using EcomBackend.Auth.Services.Interfaces;
using EcomBackend.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace EcomBackend.Auth.Services
{
    public class CustomerService : ICustomerService
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        public CustomerService(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // ============================== DASHBOARD ==============================

        public async Task<CustomerResultDto> GetDashboardSummaryAsync(int userId)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user is null) return new CustomerResultDto(false, "Account not found");

            // Lightweight projection just for the totals - avoids loading every OrderItem.
            var orderTotals = await _db.Orders
                .Where(o => o.UserId == userId)
                .Select(o => new { o.Status, o.TotalAmount })
                .ToListAsync();

            var totalOrders = orderTotals.Count;
            var totalSpent = orderTotals
                .Where(o => !string.Equals(o.Status, "cancelled", StringComparison.OrdinalIgnoreCase))
                .Sum(o => o.TotalAmount);

            var wishlistCount = await _db.Wishlists.CountAsync(w => w.UserId == userId);
            var reviewCount = await _db.Reviews.CountAsync(r => r.UserId == userId);

            // Tier is derived from spend against your CustomerTierConfig lookup table,
            // not stored on the user - highest MinSpent threshold the customer clears.
            var tierConfigs = await _db.CustomerTierConfigs
                .OrderByDescending(t => t.MinSpent)
                .ToListAsync();
            var matchedTier = tierConfigs.FirstOrDefault(t =>
                totalSpent >= t.MinSpent && (t.MaxSpent == null || totalSpent <= t.MaxSpent));

            var recentOrderEntities = await _db.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .Take(3)
                .Include(o => o.OrderItems)
                .ToListAsync();

            var recentOrders = recentOrderEntities.Select(o => new RecentOrderDto(
                o.Id,
                o.Status,
                o.TotalAmount,
                o.OrderItems.Sum(i => i.Quantity),
                o.OrderItems.FirstOrDefault()?.ProductImageSnapshot,
                o.CreatedAt)).ToList();

            var summary = new DashboardSummaryDto(
                user.DisplayName,
                user.Email,
                user.AvatarUrl,
                user.CreatedAt,
                totalOrders,
                totalSpent,
                wishlistCount,
                reviewCount,
                matchedTier is null ? null : new TierDto(matchedTier.TierName, matchedTier.ColorClass),
                recentOrders);

            return new CustomerResultDto(true, "OK", summary);
        }

        // ============================== ADDRESS ==============================
        // Your schema has a genuine 1:1 relationship between User and UserAddress
        // (HasOne(...).WithOne(...) with a unique FK), so this manages ONE address,
        // not a list. See README_INTEGRATION.md if you want to move to a real
        // one-to-many address book later.

        public async Task<CustomerResultDto> GetAddressAsync(int userId)
        {
            var address = await _db.UserAddresses.FirstOrDefaultAsync(a => a.UserId == userId);
            return new CustomerResultDto(true, "OK", address is null ? null : ToAddressDto(address));
        }

        public async Task<CustomerResultDto> UpsertAddressAsync(int userId, UpsertAddressDto dto)
        {
            var address = await _db.UserAddresses.FirstOrDefaultAsync(a => a.UserId == userId);
            var now = DateTime.UtcNow;

            if (address is null)
            {
                address = new UserAddress { UserId = userId, IsDefault = true, CreatedAt = now };
                _db.UserAddresses.Add(address);
            }

            address.Label = dto.Label;
            address.AddressType = dto.AddressType;
            address.FullName = dto.FullName;
            address.Phone = dto.Phone;
            address.AddressLine1 = dto.AddressLine1;
            address.AddressLine2 = dto.AddressLine2;
            address.City = dto.City;
            address.State = dto.State;
            address.PostalCode = dto.PostalCode;
            address.Country = dto.Country;
            address.UpdatedAt = now;

            await _db.SaveChangesAsync();
            return new CustomerResultDto(true, "Address saved", ToAddressDto(address));
        }

        public async Task<CustomerResultDto> DeleteAddressAsync(int userId)
        {
            var address = await _db.UserAddresses.FirstOrDefaultAsync(a => a.UserId == userId);
            if (address is null) return new CustomerResultDto(false, "No address to delete");

            _db.UserAddresses.Remove(address);
            await _db.SaveChangesAsync();
            return new CustomerResultDto(true, "Address removed");
        }

        // ============================== AVATAR ==============================

        public async Task<CustomerResultDto> UpdateAvatarAsync(int userId, IFormFile file)
        {
            if (file is null || file.Length == 0)
                return new CustomerResultDto(false, "No file uploaded");

            if (file.Length > 5 * 1024 * 1024)
                return new CustomerResultDto(false, "Image must be smaller than 5MB");

            if (string.IsNullOrEmpty(file.ContentType) || !file.ContentType.StartsWith("image/"))
                return new CustomerResultDto(false, "File must be an image");

            var user = await _db.Users.FindAsync(userId);
            if (user is null) return new CustomerResultDto(false, "Account not found");

            var ext = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(ext)) ext = ".jpg";
            var fileName = $"{userId}_{Guid.NewGuid():N}{ext}";

            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadsDir = Path.Combine(webRoot, "uploads", "avatars");
            Directory.CreateDirectory(uploadsDir);

            var fullPath = Path.Combine(uploadsDir, fileName);
            await using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Stored as a relative path - the frontend resolves it against the API's
            // origin (not the /api base), since static files aren't served under /api.
            user.AvatarUrl = $"/uploads/avatars/{fileName}";
            user.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return new CustomerResultDto(true, "Avatar updated", new AvatarResultDto(user.AvatarUrl));
        }

        // ============================== HELPERS ==============================

        private static AddressDto ToAddressDto(UserAddress a) => new(
            a.Id, a.Label, a.AddressType, a.FullName, a.Phone,
            a.AddressLine1, a.AddressLine2, a.City, a.State, a.PostalCode, a.Country);




     

        public async Task<CustomerResultDto> GetOrderStatusAsync(int userId, int orderId)
        {
            var order = await _db.Orders
                .Where(o => o.Id == orderId && o.UserId == userId)
                .Select(o => new OrderStatusDto(o.Id, o.Status, o.PaymentStatus, o.CreatedAt, o.TotalAmount))
                .FirstOrDefaultAsync();

            return order is null
                ? new CustomerResultDto(false, "Order not found")
                : new CustomerResultDto(true, "OK", order);
        }


    }
}
