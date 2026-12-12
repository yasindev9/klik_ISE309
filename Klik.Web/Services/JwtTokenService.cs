using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Klik.Entities;
using Microsoft.IdentityModel.Tokens;

namespace Klik.Web.Services;

public class JwtSettings
{
    public string Issuer { get; init; } = "KlikVet";
    public string Audience { get; init; } = "KlikMcpClients";
    public byte[] SigningKeyBytes { get; init; } = [];
    public int ExpirationHours { get; init; } = 12;

    public static JwtSettings FromConfiguration(IConfiguration configuration)
    {
        var rawKey = configuration["Jwt:Key"];
        var keyBytes = string.IsNullOrWhiteSpace(rawKey)
            ? RandomNumberGenerator.GetBytes(32)
            : SHA256.HashData(Encoding.UTF8.GetBytes(rawKey));

        return new JwtSettings
        {
            Issuer = configuration["Jwt:Issuer"] ?? "KlikVet",
            Audience = configuration["Jwt:Audience"] ?? "KlikMcpClients",
            SigningKeyBytes = keyBytes
        };
    }
}

public class JwtTokenService
{
    private readonly JwtSettings _settings;

    public JwtTokenService(JwtSettings settings)
    {
        _settings = settings;
    }

    public (string Token, DateTime ExpiresAtUtc) GenerateToken(ApplicationUser user, IList<string> roles)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Name, user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(_settings.SigningKeyBytes),
            SecurityAlgorithms.HmacSha256);

        var expiresAtUtc = DateTime.UtcNow.AddHours(_settings.ExpirationHours);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc);
    }
}
