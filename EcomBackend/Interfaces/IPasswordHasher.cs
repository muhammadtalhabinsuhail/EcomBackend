namespace EcomBackend.Auth.Services.Interfaces
{
    /// <summary>
    /// PILLAR: ABSTRACTION
    /// AuthService only ever talks to this interface. It has no idea whether the real
    /// implementation uses PBKDF2, BCrypt, Argon2, or anything else - that detail is
    /// entirely hidden behind Hash()/Verify().
    /// </summary>
    public interface IPasswordHasher
    {
        string Hash(string plainTextPassword);
        bool Verify(string plainTextPassword, string storedHash);
    }
}
