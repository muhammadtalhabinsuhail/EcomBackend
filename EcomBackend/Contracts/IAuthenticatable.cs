namespace EcomBackend.Auth.Contracts
{
    /// <summary>
    /// PILLAR: ABSTRACTION
    /// Your real EF-scaffolded tables "User" (customers) and "AdminUser" (staff) are two
    /// separate, unrelated classes with no common base - that's fine, that's how DB-first
    /// scaffolding works. Instead of forcing a fake class hierarchy on top of your schema,
    /// this interface is the contract the Auth module actually programs against.
    /// Both entities implement it (see Models/AuthAccountExtensions.cs), so AuthService and
    /// TokenService never need to know or care which concrete table a record came from.
    /// </summary>
    public interface IAuthenticatable
    {
        int Id { get; }
        string Email { get; }
        string PasswordHash { get; }

        /// <summary>Human-friendly name, computed from FirstName + LastName.</summary>
        string DisplayName { get; }

        /// <summary>True only when Status == "active".</summary>
        bool IsActive { get; }

        /// <summary>
        /// PILLAR: POLYMORPHISM
        /// Same method signature on both entity types, different implementation per type.
        /// A caller holding an IAuthenticatable reference gets the correct answer
        /// ("Customer" or "Admin") without any if/else or type-checking.
        /// </summary>
        string GetAccountType();
    }
}
