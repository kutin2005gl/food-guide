using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace WebAPI.Authentication;

public sealed class JwtTokens
{
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _lifetimeMinutes;
    private readonly SymmetricSecurityKey _key;

    public JwtTokens(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var settings = configuration.GetSection("Jwt");
        var key = settings["Key"];
        UsesTemporaryKey = string.IsNullOrWhiteSpace(key);
        if (UsesTemporaryKey && !environment.IsDevelopment())
        {
            throw new InvalidOperationException("Jwt:Key must be configured outside Development.");
        }

        var keyBytes = UsesTemporaryKey ? RandomNumberGenerator.GetBytes(32) : Encoding.UTF8.GetBytes(key!);
        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException("Jwt:Key must be at least 32 UTF-8 bytes.");
        }

        _key = new SymmetricSecurityKey(keyBytes);
        _issuer = settings["Issuer"] ?? "FoodGuide.WebAPI";
        _audience = settings["Audience"] ?? "FoodGuide.WebAdmin";
        if (string.IsNullOrWhiteSpace(_issuer) || string.IsNullOrWhiteSpace(_audience))
        {
            throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience must be non-empty when configured.");
        }

        _lifetimeMinutes = settings.GetValue("LifetimeMinutes", 480);
        if (_lifetimeMinutes <= 0)
        {
            throw new InvalidOperationException("Jwt:LifetimeMinutes must be greater than zero.");
        }
    }

    public bool UsesTemporaryKey { get; }

    internal TokenValidationParameters ValidationParameters => new()
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = _key,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ValidateIssuer = true,
        ValidIssuer = _issuer,
        ValidateAudience = true,
        ValidAudience = _audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    public (string Token, DateTimeOffset ExpiresAt) Issue(int userId)
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var expiresAt = now.AddMinutes(_lifetimeMinutes);
        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: [new Claim(JwtRegisteredClaimNames.Sub, userId.ToString(CultureInfo.InvariantCulture))],
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(_key, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
