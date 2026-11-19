using GameBackend.Application.Interfaces;
using GameBackend.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace GameBackend.Infrastructure.Services;

public class JwtService : IJwtService
{
    private readonly IConfiguration _config;

    public JwtService(IConfiguration config)
    {
        _config = config;
    }

    public string GenerateAccessToken(User user)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var secret = _config["JWT_SECRET"] ?? _config["Jwt:Secret"]
            ?? throw new InvalidOperationException("JWT secret not configured");
        var key = Encoding.ASCII.GetBytes(secret);
        var minutes = double.Parse(_config["JWT_ACCESS_TOKEN_MINUTES"] ?? _config["Jwt:AccessTokenMinutes"] ?? "60");

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.FullName ?? user.Email),
                new Claim("login_session", user.CurrentLoginSessionId.ToString())
            }),
            Expires = DateTime.UtcNow.AddMinutes(minutes),
            Issuer = _config["JWT_ISSUER"] ?? _config["Jwt:Issuer"],
            Audience = _config["JWT_AUDIENCE"] ?? _config["Jwt:Audience"],
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}
