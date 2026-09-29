using GameBackend.Application.DTOs.Auth;
using GameBackend.Application.Interfaces;
using GameBackend.Domain.Entities;
using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Google.Apis.Auth;

namespace GameBackend.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly GameDbContext _context;
    private readonly IConfiguration _config;

    public AuthService(GameDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            throw new Exception("Email already exists");

        int userCount = await _context.Users.CountAsync();
        string defaultDisplayName = $"Player{(userCount + 1).ToString("D4")}";

        var user = new User
        {
            Email = request.Email,
            Username = string.IsNullOrEmpty(request.Username) ? request.Email.Split('@')[0] : request.Username,
            DisplayName = defaultDisplayName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return GenerateAuthResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
        
        if (user == null || string.IsNullOrEmpty(user.PasswordHash))
            throw new Exception("Invalid credentials");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new Exception("Invalid credentials");

        return GenerateAuthResponse(user);
    }

    public async Task<AuthResponse> GoogleLoginAsync(GoogleLoginRequest request)
    {
        var clientId = _config["GOOGLE_CLIENT_ID"];
        
        GoogleJsonWebSignature.Payload payload;
        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings()
            {
                Audience = new List<string>() { clientId! }
            };
            payload = await GoogleJsonWebSignature.ValidateAsync(request.IdToken, settings);
        }
        catch
        {
            throw new Exception("Invalid Google token");
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == payload.Email);
        
        if (user == null)
        {
            // Register new user from Google
            user = new User
            {
                Email = payload.Email,
                Username = payload.Name,
                DisplayName = payload.Name,
                AvatarUrl = payload.Picture,
                PasswordHash = "" // No password since they use Google
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
        }
        else
        {
            // Update info if needed (đồng bộ)
            if (string.IsNullOrEmpty(user.AvatarUrl)) user.AvatarUrl = payload.Picture;
            if (string.IsNullOrEmpty(user.DisplayName)) user.DisplayName = payload.Name;
            await _context.SaveChangesAsync();
        }

        return GenerateAuthResponse(user);
    }

    private AuthResponse GenerateAuthResponse(User user)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var secret = _config["JWT_SECRET"] ?? _config["Jwt:Secret"];
        var key = Encoding.ASCII.GetBytes(secret!);
        
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.Username)
            }),
            Expires = DateTime.UtcNow.AddMinutes(double.Parse(_config["JWT_ACCESS_TOKEN_MINUTES"] ?? _config["Jwt:AccessTokenMinutes"] ?? "60")),
            Issuer = _config["JWT_ISSUER"] ?? _config["Jwt:Issuer"],
            Audience = _config["JWT_AUDIENCE"] ?? _config["Jwt:Audience"],
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        
        // Return without Refresh Token for simplicity, or implement Refresh Token logic here
        return new AuthResponse
        {
            AccessToken = tokenHandler.WriteToken(token),
            RefreshToken = "dummy-refresh-token", // Implement RefreshToken generation if needed
            UserId = user.Id,
            Username = user.Username
        };
    }
}
