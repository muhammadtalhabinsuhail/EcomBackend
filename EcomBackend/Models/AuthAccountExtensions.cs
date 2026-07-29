using System.ComponentModel.DataAnnotations.Schema;
using EcomBackend.Auth.Contracts;

// IMPORTANT: this file must stay in the SAME namespace as your scaffolded entities
// (EcomBackend.Models) and must NOT be placed in the same file as the generated
// User.cs / AdminUser.cs, so that if you ever re-scaffold the database, this file
// survives untouched. It relies on those classes already being declared `partial`,
// which they are in your Merged_All_Models.cs.

namespace EcomBackend.Models
{
    /// <summary>
    /// PILLAR: INHERITANCE / ABSTRACTION (interface implementation)
    /// Extends the existing "User" (customer) entity to satisfy IAuthenticatable.
    /// [NotMapped] tells EF Core these are computed, not physical columns - they read
    /// from FirstName/LastName/Status, which already exist on the scaffolded table.
    /// </summary>
    public partial class User : IAuthenticatable
    {
        [NotMapped]
        public string DisplayName => $"{FirstName} {LastName}".Trim();

        [NotMapped]
        public bool IsActive => Status == "active";

        public string GetAccountType() => "Customer";
    }

    /// <summary>
    /// PILLAR: INHERITANCE / ABSTRACTION (interface implementation)
    /// Extends the existing "AdminUser" (staff) entity the same way. Note this is a
    /// DIFFERENT implementation of GetAccountType() than User's - that's the
    /// polymorphism: two unrelated classes, same contract, different runtime behavior.
    /// AdminUser.Role (e.g. "manager", "super_admin") is a separate, finer-grained
    /// concept from AccountType and is preserved as-is for authorization checks.
    /// </summary>
    public partial class AdminUser : IAuthenticatable
    {
        [NotMapped]
        public string DisplayName => $"{FirstName} {LastName}".Trim();

        [NotMapped]
        public bool IsActive => Status == "active";

        public string GetAccountType() => "Admin";
    }
}
