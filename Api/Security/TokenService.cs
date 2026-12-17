using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Api.Contracts;
using Domain;
using Microsoft.IdentityModel.Tokens;

namespace Api.Security;

public sealed class TokenService(JwtSettings settings) : ITokenService
{
    public AuthResponse CreateToken(AppUser user)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(settings.ExpiryMinutes);

        var claims = new[]
        {
            new System.Security.Claims.Claim(JwtRegisteredClaimNames.Sub,user.Id.ToString()),
            new System.Security.Claims.Claim("name", user.FullName),
            new System.Security.Claims.Claim("role", user.Role),
            new System.Security.Claims.Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new System.Security.Claims.Claim(
                JwtRegisteredClaimNames.Iat, 
                new DateTimeOffset(now).ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64
            )
        };

        var key = new SymmetricSecurityKey(Convert.FromBase64String(settings.Key));

        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler() .WriteToken(token);

        return new AuthResponse(user.Id, user.FullName, user.Email, user.Role, accessToken, expiresAt);
    }
}