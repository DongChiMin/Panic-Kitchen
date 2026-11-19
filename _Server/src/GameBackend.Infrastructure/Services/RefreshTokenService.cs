using GameBackend.Application.Interfaces;
using GameBackend.Domain.Entities;
using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Security.Cryptography;
using System.Text;

namespace GameBackend.Infrastructure.Services;

public class RefreshTokenService : IRefreshTokenService
{
    private readonly GameDbContext _context;
    private readonly IConfiguration _config;

    public RefreshTokenService(GameDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    public async Task<string> CreateRefreshTokenAsync(Guid userId)
    {
        var (token, hash) = GenerateRefreshToken();
        var refreshDays = int.Parse(_config["JWT_REFRESH_TOKEN_DAYS"] ?? _config["Jwt:RefreshTokenDays"] ?? "7");
        
        _context.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            LoginSessionId = await _context.Users.Where(u => u.Id == userId).Select(u => u.CurrentLoginSessionId).SingleAsync(),
            TokenHash = hash,
            ExpDate = DateTime.UtcNow.AddDays(refreshDays)
        });

        var expiredTokens = _context.RefreshTokens
            .Where(t => t.UserId == userId && (t.IsRevoked || t.ExpDate < DateTime.UtcNow));
        _context.RefreshTokens.RemoveRange(expiredTokens);

        await _context.SaveChangesAsync();
        return token;
    }

    public async Task<User> ValidateAndRevokeRefreshTokenAsync(string refreshToken)
    {
        var tokenHash = HashToken(refreshToken);
        var stored = await _context.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash && !t.IsRevoked);

        if (stored == null || stored.ExpDate < DateTime.UtcNow ||
            stored.LoginSessionId == Guid.Empty || stored.LoginSessionId != stored.User.CurrentLoginSessionId)
            throw new Exception("Invalid or expired refresh token");

        if (!stored.User.IsActive)
        {
            stored.IsRevoked = true;
            await _context.SaveChangesAsync();
            throw new Exception("Account is deactivated");
        }

        var now = DateTime.UtcNow;
        var updated = await _context.RefreshTokens
            .Where(t => t.Id == stored.Id && !t.IsRevoked && t.ExpDate >= now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.IsRevoked, true));
        if (updated != 1)
            throw new Exception("Invalid or expired refresh token");

        return stored.User;
    }

    public Task RevokeAllForUserAsync(Guid userId) => _context.RefreshTokens
        .Where(t => t.UserId == userId && !t.IsRevoked)
        .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.IsRevoked, true));

    private static (string token, string hash) GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        var token = Convert.ToBase64String(bytes);
        return (token, HashToken(token));
    }

    private static string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
