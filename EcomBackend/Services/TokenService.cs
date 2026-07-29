using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EcomBackend.Auth.Domain;
using EcomBackend.Auth.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace EcomBackend.Auth.Services
{
    public class TokenService : ITokenService
    {
        private readonly IConfiguration _config;

        public TokenService(IConfiguration config)
        {
            _config = config;
        }

        public string GenerateJwtToken(AuthPrincipal principal)
        {
            // POLYMORPHISM IN ACTION: `principal.Role` and `principal.ExtraClaims()` resolve
            // differently depending on whether `principal` is really a CustomerPrincipal or
            // an AdminPrincipal - this method has no idea which one it got, and doesn't need to.
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, principal.Id.ToString()),
                new(ClaimTypes.Email, principal.Email),
                new(ClaimTypes.Name, principal.DisplayName),
                new(ClaimTypes.Role, principal.Role)
            };

            foreach (var (key, value) in principal.ExtraClaims())
                claims.Add(new Claim(key, value));

            var key2 = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var credentials = new SigningCredentials(key2, SecurityAlgorithms.HmacSha256);

            var expiryHours = double.TryParse(_config["Jwt:ExpiryHours"], out var h) ? h : 8;

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(expiryHours),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public string GeneratePasswordResetToken() =>
            Convert.ToHexString(RandomNumberGenerator.GetBytes(32)); // 64-char random hex token
    }
}
