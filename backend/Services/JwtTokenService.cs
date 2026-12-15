using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ExamSphere.Api.DTOs;
using ExamSphere.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace ExamSphere.Api.Services;

public sealed class JwtTokenService(IConfiguration configuration, TimeProvider timeProvider)
{
    public AuthResponse Create(User user)
    {
        var signingKey = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(signingKey))
        {
            throw new InvalidOperationException("JWT signing configuration is missing.");
        }

        var issuer = configuration["Jwt:Issuer"] ?? "ExamSphere";
        var audience = configuration["Jwt:Audience"] ?? "ExamSphereClient";
        var minutes = int.TryParse(configuration["Jwt:ExpirationMinutes"], out var configuredMinutes)
            ? Math.Clamp(configuredMinutes, 5, 240)
            : 60;
        var expires = timeProvider.GetUtcNow().AddMinutes(minutes);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            notBefore: timeProvider.GetUtcNow().UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: credentials);

        return new AuthResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            "Bearer",
            expires.UtcDateTime,
            new CurrentUserResponse(user.Id, user.FullName, user.Email, user.Role.ToString()));
    }
}
