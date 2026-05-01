// ============================================================
// Application Layer - JwtService
// ============================================================
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AdminPortalApi.Application.Interfaces;
using AdminPortalApi.Domain.Entities;
using Microsoft.IdentityModel.Tokens;

namespace AdminPortalApi.Application.Services
{
    public class JwtService : IJwtService
    {
        private readonly IConfiguration _config;
        public JwtService(IConfiguration config) { _config = config; }

        public string GenerateAdminToken(AdminUser admin)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, $"admin_{admin.Id}"),
                new Claim(ClaimTypes.Name, admin.DisplayName),
                new Claim(ClaimTypes.Role, admin.Role),
                new Claim("admin_id", admin.Id.ToString()),
                new Claim("token_type", "admin")
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:SecretKey"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiration = DateTime.UtcNow.AddHours(_config.GetValue<int>("Jwt:ExpirationHours", 24));

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: expiration,
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
