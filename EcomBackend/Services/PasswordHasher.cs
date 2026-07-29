using System;
using System.Security.Cryptography;
using EcomBackend.Auth.Services.Interfaces;

namespace EcomBackend.Auth.Services
{
    /// <summary>
    /// PILLAR: ENCAPSULATION
    /// Salt generation, iteration count, and key size are all private implementation
    /// details a caller can never see or tamper with - only Hash()/Verify() are exposed,
    /// per the IPasswordHasher contract.
    /// </summary>
    public class PasswordHasher : IPasswordHasher
    {
        private const int SaltSizeBytes = 16;
        private const int KeySizeBytes = 32;
        private const int Iterations = 100_000;

        public string Hash(string plainTextPassword)
        {
            var salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
            var key = Rfc2898DeriveBytes.Pbkdf2(plainTextPassword, salt, Iterations, HashAlgorithmName.SHA256, KeySizeBytes);
            return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
        }

        public bool Verify(string plainTextPassword, string storedHash)
        {
            var parts = storedHash.Split('.');
            if (parts.Length != 2) return false;

            var salt = Convert.FromBase64String(parts[0]);
            var expectedKey = Convert.FromBase64String(parts[1]);
            var actualKey = Rfc2898DeriveBytes.Pbkdf2(plainTextPassword, salt, Iterations, HashAlgorithmName.SHA256, KeySizeBytes);

            return CryptographicOperations.FixedTimeEquals(expectedKey, actualKey);
        }
    }
}
