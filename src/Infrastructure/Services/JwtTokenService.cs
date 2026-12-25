using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Portfolio.Application.Interfaces;

namespace Portfolio.Infrastructure.Services;

public sealed class JwtTokenService(IConfiguration configuration) : IJwtTokenService
{
    public string CreateAccessToken(Guid userId, string email, string role)
    {
        // Empty string in appsettings must fall back like Program.cs validation does,
        // otherwise signing throws (IDX10703) and login returns 500.
        var key = string.IsNullOrWhiteSpace(configuration["Jwt:Key"])
            ? "dev-jwt-key-change-me-in-production-0123456789"
            : configuration["Jwt:Key"];
        var issuer = string.IsNullOrWhiteSpace(configuration["Jwt:Issuer"]) ? "PortfolioApi" : configuration["Jwt:Issuer"];
        var audience = string.IsNullOrWhiteSpace(configuration["Jwt:Audience"]) ? "PortfolioFrontend" : configuration["Jwt:Audience"];

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(ClaimTypes.Role, role),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            expires: DateTime.UtcNow.AddMinutes(20),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string CreateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }
}
