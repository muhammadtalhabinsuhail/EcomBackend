using EcomBackend.Auth.Domain;

namespace EcomBackend.Auth.Services.Interfaces
{
    public interface ITokenService
    {
        /// <summary>
        /// Takes the abstract AuthPrincipal (not a concrete User/AdminUser) and produces a
        /// signed JWT. Because the parameter type is the base class, this single method
        /// correctly issues tokens for both customers and admins via runtime polymorphism.
        /// </summary>
        string GenerateJwtToken(AuthPrincipal principal);

        /// <summary>Random opaque token used for password-reset links (not a JWT).</summary>
        string GeneratePasswordResetToken();
    }
}
