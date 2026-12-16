using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using StockAlerta.Domain.Entities;

namespace StockAlerta.API.Authentication;

public sealed record SessionUser(Guid Id, string Email, string Role);
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, SessionUser User);

public sealed class JwtTokens
{
    private const string Issuer = "StockAlerta.API";
    private const string Audience = "StockAlerta.Web";
    private readonly SymmetricSecurityKey _key;

    public JwtTokens(IConfiguration configuration, IHostEnvironment environment)
    {
        var secret = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(secret) && !environment.IsDevelopment())
            throw new InvalidOperationException("Configura Jwt__SigningKey con una clave aleatoria en Base64.");

        // En desarrollo, al reiniciar la API se invalidan las sesiones de la clave temporal.
        var bytes = string.IsNullOrWhiteSpace(secret)
            ? RandomNumberGenerator.GetBytes(32)
            : Convert.FromBase64String(secret);
        if (bytes.Length < 32)
            throw new InvalidOperationException("La clave JWT requiere al menos 32 bytes.");

        _key = new SymmetricSecurityKey(bytes);
    }

    public TokenValidationParameters Validation => new()
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = _key,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        RequireSignedTokens = true,
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Audience,
        RequireExpirationTime = true,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        RoleClaimType = "role",
        NameClaimType = "email"
    };

    public LoginResponse Issue(User user, DateTimeOffset now)
    {
        var expires = DateTimeOffset.FromUnixTimeSeconds(now.AddMinutes(30).ToUnixTimeSeconds());
        var identity = new SessionUser(user.Id, user.Email, user.Role.ToString());
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Subject = new ClaimsIdentity([
                new Claim("sub", identity.Id.ToString()),
                new Claim("email", identity.Email),
                new Claim("role", identity.Role),
                new Claim("jti", Guid.NewGuid().ToString())
            ]),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256)
        });
        return new LoginResponse(token, expires, identity);
    }
}
