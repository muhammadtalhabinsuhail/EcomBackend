using System.Collections.Generic;
using EcomBackend.Models;

namespace EcomBackend.Auth.Domain
{
    /// <summary>
    /// PILLAR: INHERITANCE + ENCAPSULATION
    /// This is the classical abstract-base-class hierarchy your assignment asks for,
    /// deliberately kept OUT of the EF entities (which must stay plain/persistence-only)
    /// and placed in a small domain layer instead. It wraps whichever entity logged in
    /// and exposes only what the token/claims machinery needs - the raw User/AdminUser
    /// row is never passed any further down the pipeline than AuthService.
    /// Properties are get-only and set once via the constructor: fully encapsulated,
    /// immutable snapshots.
    /// </summary>
    public abstract class AuthPrincipal
    {
        public int Id { get; }
        public string Email { get; }
        public string DisplayName { get; }

        protected AuthPrincipal(int id, string email, string displayName)
        {
            Id = id;
            Email = email;
            DisplayName = displayName;
        }

        /// <summary>PILLAR: POLYMORPHISM - abstract, every derived principal must define it.</summary>
        public abstract string Role { get; }

        /// <summary>
        /// PILLAR: POLYMORPHISM - virtual with a default, overridden by AdminPrincipal to add
        /// its own extra claim. TokenService calls this once, on an AuthPrincipal reference,
        /// and gets back whichever version actually applies at runtime.
        /// </summary>
        public virtual Dictionary<string, string> ExtraClaims() => new();
    }

    /// <summary>PILLAR: INHERITANCE - CustomerPrincipal IS-A AuthPrincipal.</summary>
    public sealed class CustomerPrincipal : AuthPrincipal
    {
        public string Phone { get; }

        public CustomerPrincipal(User user) : base(user.Id, user.Email, user.DisplayName)
        {
            Phone = user.Phone ?? string.Empty;
        }

        public override string Role => "Customer";

        public override Dictionary<string, string> ExtraClaims() =>
            new() { ["phone"] = Phone };
    }

    /// <summary>PILLAR: INHERITANCE - AdminPrincipal IS-A AuthPrincipal.</summary>
    public sealed class AdminPrincipal : AuthPrincipal
    {
        /// <summary>The fine-grained job role from AdminUser.Role, e.g. "manager", "super_admin".</summary>
        public string AdminRole { get; }

        public AdminPrincipal(AdminUser admin) : base(admin.Id, admin.Email, admin.DisplayName)
        {
            AdminRole = admin.Role;
        }

        public override string Role => "Admin";

        public override Dictionary<string, string> ExtraClaims() =>
            new() { ["adminRole"] = AdminRole };
    }
}
