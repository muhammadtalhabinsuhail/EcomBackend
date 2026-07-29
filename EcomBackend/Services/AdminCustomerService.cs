using EcomBackend.DTOs;
using EcomBackend.Interfaces;
using EcomBackend.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace EcomBackend.Services
{
    /// <summary>
    /// OOP NOTE:
    ///  - Abstraction: implements ICustomerService, so AdminController only ever
    ///    talks to the interface, never to this class directly.
    ///  - Inheritance: extends BaseCustomerAnalyticsService and reuses its tier /
    ///    formatting helpers instead of re-writing them here.
    ///  - Encapsulation: _context is private to the class hierarchy (protected in the
    ///    base class); nothing outside Services/ can touch EF Core directly.
    /// </summary>
    public class AdminCustomerService : BaseCustomerAnalyticsService, IAdminCustomerService
    {
        public AdminCustomerService(AppDbContext context) : base(context)
        {
        }

        public async Task<CustomerPagedResult<CustomerListItemDto>> GetAllAsync(
            string? search,
            string? status,
            int page,
            int pageSize)
        {
            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(u =>
                    u.FirstName.ToLower().Contains(term) ||
                    u.LastName.ToLower().Contains(term) ||
                    u.Email.ToLower().Contains(term));
            }

            // "New" from the old mock UI is skipped — it isn't a value in the
            // users.status CHECK constraint (active | inactive | banned).
            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                var normalized = status.ToLower();
                query = query.Where(u => u.Status.ToLower() == normalized);
            }

            var totalCount = await query.CountAsync();

            var page_ = Math.Max(1, page);
            var pageSize_ = Math.Max(1, pageSize);

            var rows = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((page_ - 1) * pageSize_)
                .Take(pageSize_)
                .Select(u => new
                {
                    u.Id,
                    u.FirstName,
                    u.LastName,
                    u.Email,
                    u.Phone,
                    u.AvatarUrl,
                    u.Status,
                    u.CreatedAt,
                    OrderCount = u.Orders.Count,
                    TotalSpent = u.Orders.Sum(o => (decimal?)o.TotalAmount) ?? 0m
                })
                .ToListAsync();

            var tiers = await LoadTierConfigAsync();

            var items = rows.Select(r => new CustomerListItemDto
            {
                Id = r.Id,
                Name = $"{r.FirstName} {r.LastName}".Trim(),
                Email = r.Email,
                Phone = r.Phone,
                AvatarUrl = r.AvatarUrl,
                Status = FormatStatus(r.Status),
                Joined = r.CreatedAt.ToString("MMM dd, yyyy"),
                Orders = r.OrderCount,
                Spent = r.TotalSpent,
                Tier = DetermineTier(r.TotalSpent, tiers)
            }).ToList();

            var totalPages = pageSize_ > 0
                ? (int)Math.Ceiling(totalCount / (double)pageSize_)
                : 0;

            return new CustomerPagedResult<CustomerListItemDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page_,
                PageSize = pageSize_,
                TotalPages = totalPages
            };
        }

        public async Task<CustomerDetailDto?> GetByIdAsync(int id)
        {
            var user = await _context.Users
                .Include(u => u.UserAddress)
                .Include(u => u.Orders)
                    .ThenInclude(o => o.OrderItems)
                .Include(u => u.Wishlists)
                .Include(u => u.Reviews)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null) return null;

            var totalSpent = user.Orders.Sum(o => o.TotalAmount);
            var tiers = await LoadTierConfigAsync();

            string? address = null;
            var a = user.UserAddress;
            if (a != null)
            {
                var line2 = string.IsNullOrWhiteSpace(a.AddressLine2) ? "" : $", {a.AddressLine2}";
                address = $"{a.AddressLine1}{line2}, {a.City}, {a.State} {a.PostalCode}, {a.Country}";
            }

            var recentOrders = user.Orders
                .OrderByDescending(o => o.CreatedAt)
                .Take(10)
                .Select(o => new RecentOrderDto
                {
                    Id = FormatOrderCode(o.Id),
                    Date = o.CreatedAt.ToString("MMM dd, yyyy"),
                    Status = FormatStatus(o.Status),
                    Total = o.TotalAmount,
                    Items = o.OrderItems.Sum(oi => oi.Quantity)
                })
                .ToList();

            return new CustomerDetailDto
            {
                Id = user.Id,
                Name = $"{user.FirstName} {user.LastName}".Trim(),
                Email = user.Email,
                Phone = user.Phone,
                AvatarUrl = user.AvatarUrl,
                Status = FormatStatus(user.Status),
                Joined = user.CreatedAt.ToString("MMM dd, yyyy"),
                Address = address,
                Orders = user.Orders.Count,
                Spent = totalSpent,
                Wishlist = user.Wishlists.Count,
                Reviews = user.Reviews.Count,
                Tier = DetermineTier(totalSpent, tiers),
                RecentOrders = recentOrders
            };
        }
    }
}