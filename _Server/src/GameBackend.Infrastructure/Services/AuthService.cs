using GameBackend.Application.DTOs.Auth;
using GameBackend.Application.Interfaces;
using GameBackend.Domain.Entities;
using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Data;
using GameBackend.Application.Exceptions;

namespace GameBackend.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly GameDbContext _context;
    private readonly IJwtService _jwtService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IFirebaseAuthService _firebaseAuthService;

    public AuthService(
        GameDbContext context, 
        IJwtService jwtService, 
        IRefreshTokenService refreshTokenService,
        IFirebaseAuthService firebaseAuthService)
    {
        _context = context;
        _jwtService = jwtService;
        _refreshTokenService = refreshTokenService;
        _firebaseAuthService = firebaseAuthService;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            throw new Exception("Email and password are required");

        var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
        if (existingUser != null)
        {
            if (!string.IsNullOrEmpty(existingUser.GoogleUid))
                throw new Exception("This email is already linked to a Google account. Please login with Google.");
            throw new Exception("Email already exists");
        }

        var user = new User
        {
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };
        
        if (!string.IsNullOrWhiteSpace(request.Username))
        {
            user.FullName = request.Username;
        }
        else
        {
            user.FullName = $"Player{user.Id.ToString().Substring(0, 4).ToUpper()}";
        }

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return await StartLoginAsync(user, isNewAccount: true);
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

        if (!user.IsActive)
        {
            if (user.DeletionScheduledAt > DateTime.UtcNow) throw new AccountPendingDeletionException();
            throw new Exception("Invalid credentials");
        }

        return await StartLoginAsync(user);
    }

    public async Task<AuthResponse> GoogleLoginAsync(GoogleLoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdToken))
            throw new Exception("Firebase ID token is required");

        var decodedToken = await _firebaseAuthService.VerifyIdTokenAsync(request.IdToken);

        if (string.IsNullOrEmpty(decodedToken.Email))
            throw new Exception("Google account must have an email");

        var user = await _context.Users.FirstOrDefaultAsync(u => u.GoogleUid == decodedToken.Uid)
                ?? await _context.Users.FirstOrDefaultAsync(u => u.Email == decodedToken.Email);

        if (user != null && !user.IsActive)
        {
            if (user.GoogleUid == decodedToken.Uid && user.DeletionScheduledAt > DateTime.UtcNow)
                throw new AccountPendingDeletionException();
            throw new Exception("Invalid credentials");
        }

        bool isNewAccount = user == null;
        if (user == null)
        {
            int userCount = await _context.Users.CountAsync();
            user = new User
            {
                Email = decodedToken.Email,
                AvatarUrl = decodedToken.Picture,
                GoogleUid = decodedToken.Uid
            };
            user.FullName = $"Player{user.Id.ToString().Substring(0, 4).ToUpper()}";
            _context.Users.Add(user);
        }
        else
        {
            if (string.IsNullOrEmpty(user.GoogleUid)) user.GoogleUid = decodedToken.Uid;
            if (string.IsNullOrEmpty(user.AvatarUrl)) user.AvatarUrl = decodedToken.Picture;
            if (string.IsNullOrEmpty(user.FullName)) user.FullName = $"Player{user.Id.ToString().Substring(0, 4).ToUpper()}";
        }

        await _context.SaveChangesAsync();
        return await StartLoginAsync(user, isNewAccount);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user = await _refreshTokenService.ValidateAndRevokeRefreshTokenAsync(refreshToken);
        var response = await BuildAuthResponseAsync(user);
        await transaction.CommitAsync();
        return response;
    }

    private async Task<AuthResponse> StartLoginAsync(User user, bool isNewAccount = false)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        user.CurrentLoginSessionId = Guid.NewGuid();
        var lobby = await _context.LobbyMembers.AsNoTracking()
            .Where(m => m.UserId == user.Id && m.Lobby.Status != GameBackend.Domain.Enums.LobbyStatus.Inactive)
            .Select(m => m.LobbyId).FirstOrDefaultAsync();
        user.RecoveryLobbyCode = lobby;
        user.RecoveryExpiresAt = lobby == null ? null : DateTime.UtcNow.AddSeconds(90);
        await _context.SaveChangesAsync();
        await _refreshTokenService.RevokeAllForUserAsync(user.Id);
        var response = await BuildAuthResponseAsync(user);
        response.IsNewAccount = isNewAccount;
        await transaction.CommitAsync();
        return response;
    }

    private async Task<AuthResponse> BuildAuthResponseAsync(User user)
    {
        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshToken = await _refreshTokenService.CreateRefreshTokenAsync(user.Id);

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            UserId = user.Id,
            Username = user.FullName ?? user.Email,
            Email = user.Email,
            AvatarUrl = user.AvatarUrl ?? ""
        };
    }
}
