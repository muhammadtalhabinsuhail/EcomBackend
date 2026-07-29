using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EcomBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace EcomBackend.Services
{
    /// <summary>
    /// OOP NOTE — Inheritance + Polymorphism:
    ///
    /// This abstract class holds logic that is generic to "a user's buying behaviour"
    /// (which tier they fall into, how an order code / status is displayed) rather than
    /// specific to any one admin screen. CustomerService below inherits it and gets all
    /// of this for free via `: BaseCustomerAnalyticsService`.
    ///
    /// Each helper is declared `virtual`, so a subclass can override just the one rule it
    /// needs to change (e.g. a future VipCustomerService could override DetermineTier to
    /// apply a different rule for a manually-flagged VIP) while the rest of the class stays
    /// identical. The controller and CustomerService never need to know which version of
    /// the method actually runs — that decision is made at runtime, which is polymorphism.
    /// </summary>
    public abstract class BaseCustomerAnalyticsService
    {
        protected readonly AppDbContext _context;

        protected BaseCustomerAnalyticsService(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>Loads the tier ladder once (Silver/Gold/Platinum) from customer_tier_config.</summary>
        protected virtual async Task<List<CustomerTierConfig>> LoadTierConfigAsync()
        {
            return await _context.CustomerTierConfigs
                .OrderByDescending(t => t.MinSpent)
                .ToListAsync();
        }

        /// <summary>Matches a customer's lifetime spend against the tier ladder.</summary>
        protected virtual string? DetermineTier(decimal totalSpent, List<CustomerTierConfig> tiers)
        {
            foreach (var tier in tiers)
            {
                var underMax = tier.MaxSpent == null || totalSpent <= tier.MaxSpent;
                if (totalSpent >= tier.MinSpent && underMax)
                    return tier.TierName;
            }
            return null;
        }

        /// <summary>users.status ("active") → display status ("Active").</summary>
        protected virtual string FormatStatus(string dbStatus)
        {
            if (string.IsNullOrWhiteSpace(dbStatus)) return dbStatus;
            return char.ToUpper(dbStatus[0]) + dbStatus.Substring(1).ToLower();
        }

        /// <summary>orders.id (int) → a friendly order code like "SZ-00312".</summary>
        protected virtual string FormatOrderCode(int orderId) => $"SZ-{orderId:D5}";
    }
}
