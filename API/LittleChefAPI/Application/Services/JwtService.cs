// ============================================================
// Application Layer - JwtService Implementation
// ============================================================
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LittleChefAPI.Application.Interfaces;
using LittleChefAPI.Domain.Entities;
using Microsoft.IdentityModel.Tokens;

namespace LittleChefAPI.Application.Services
{
    public class JwtService : IJwtService
    {
        private readonly IConfiguration _config;

        public JwtService(IConfiguration config) { _config = config; }

        public string GenerateUserToken(User user)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.NickName ?? user.OpenId),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim("openid", user.OpenId),
                new Claim("token_type", "wx_user")
            };
            return BuildToken(claims);
        }

        private string BuildToken(Claim[] claims)
        {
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
