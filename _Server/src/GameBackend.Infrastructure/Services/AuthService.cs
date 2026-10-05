using FirebaseAdmin;
using FirebaseAdmin.Auth;
using GameBackend.Application.DTOs.Auth;
using GameBackend.Application.Interfaces;
using GameBackend.Domain.Entities;
using GameBackend.Infrastructure.Persistence;
using Google.Apis.Auth.OAuth2;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace GameBackend.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly GameDbContext _context;
    private readonly IConfiguration _config;

    public AuthService(GameDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
        EnsureFirebaseInitialized();
    }

    private void EnsureFirebaseInitialized()
    {
        if (FirebaseApp.DefaultInstance != null) return;

        var credentialPath = _config["FIREBASE_CREDENTIAL_PATH"] ?? _config["Firebase:CredentialPath"];
        if (!string.IsNullOrEmpty(credentialPath) && File.Exists(credentialPath))
        {
            FirebaseApp.Create(new AppOptions
            {
                Credential = GoogleCredential.FromFile(credentialPath)
            });
        }
        else
        {
            FirebaseApp.Create(new AppOptions
            {
                Credential = GoogleCredential.GetApplicationDefault()
            });
        }
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            throw new Exception("Email and password are required");

        var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
        if (existingUser != null)
        {
            // Email đã liên kết với tài khoản Google → không thể đăng ký thêm
            if (!string.IsNullOrEmpty(existingUser.GoogleUid))
                throw new Exception("This email is already linked to a Google account. Please login with Google.");
            throw new Exception("Email already exists");
        }

        int userCount = await _context.Users.CountAsync();
        var user = new User
        {
            Email = request.Email,
            FullName = string.IsNullOrWhiteSpace(request.Username)
                ? request.Email.Split('@')[0]
                : request.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return await GenerateAuthResponseAsync(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            throw new Exception("Invalid credentials");

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);

        if (user == null || string.IsNullOrEmpty(user.PasswordHash))
            throw new Exception("Invalid credentials");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new Exception("Invalid credentials");

        return await GenerateAuthResponseAsync(user);
    }

    public async Task<AuthResponse> GoogleLoginAsync(GoogleLoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdToken))
            throw new Exception("Firebase ID token is required");

        FirebaseToken decodedToken;
        try
        {
            decodedToken = await FirebaseAuth.DefaultInstance.VerifyIdTokenAsync(request.IdToken);
        }
        catch
        {
            throw new Exception("Invalid Firebase token");
        }

        var uid = decodedToken.Uid;
        var email = decodedToken.Claims.TryGetValue("email", out var emailClaim) ? emailClaim?.ToString() : null;
        var name = decodedToken.Claims.TryGetValue("name", out var nameClaim) ? nameClaim?.ToString() : null;
        var picture = decodedToken.Claims.TryGetValue("picture", out var picClaim) ? picClaim?.ToString() : null;

        if (string.IsNullOrEmpty(email))
            throw new Exception("Google account must have an email");

        var user = await _context.Users.FirstOrDefaultAsync(u => u.GoogleUid == uid)
                ?? await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user == null)
        {
            int userCount = await _context.Users.CountAsync();
            user = new User
            {
                Email = email,
                FullName = name ?? $"Player{(userCount + 1):D4}",
                AvatarUrl = picture,
                GoogleUid = uid
            };
            _context.Users.Add(user);
        }
        else
        {
            if (string.IsNullOrEmpty(user.GoogleUid)) user.GoogleUid = uid;
            if (string.IsNullOrEmpty(user.AvatarUrl)) user.AvatarUrl = picture;
            if (string.IsNullOrEmpty(user.FullName)) user.FullName = name;
        }

        await _context.SaveChangesAsync();
        return await GenerateAuthResponseAsync(user);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken)
    {
        var tokenHash = HashToken(refreshToken);
        var stored = await _context.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash && !t.IsRevoked);

        if (stored == null || stored.ExpDate < DateTime.UtcNow)
            throw new Exception("Invalid or expired refresh token");

        stored.IsRevoked = true;
        await _context.SaveChangesAsync();

        return await GenerateAuthResponseAsync(stored.User);
    }

    private async Task<AuthResponse> GenerateAuthResponseAsync(User user)
    {
        var accessToken = GenerateAccessToken(user);
        var (refreshToken, refreshTokenHash) = GenerateRefreshToken();

        var refreshDays = int.Parse(_config["JWT_REFRESH_TOKEN_DAYS"] ?? _config["Jwt:RefreshTokenDays"] ?? "7");
        _context.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshTokenHash,
            ExpDate = DateTime.UtcNow.AddDays(refreshDays)
        });

        var expiredTokens = _context.RefreshTokens
            .Where(t => t.UserId == user.Id && (t.IsRevoked || t.ExpDate < DateTime.UtcNow));
        _context.RefreshTokens.RemoveRange(expiredTokens);

        await _context.SaveChangesAsync();

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            UserId = user.Id,
            Username = user.FullName ?? user.Email
        };
    }

    private string GenerateAccessToken(User user)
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
                new Claim(ClaimTypes.Name, user.FullName ?? user.Email)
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
