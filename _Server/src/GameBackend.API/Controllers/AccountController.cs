using GameBackend.API.Constants;
using GameBackend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using GameBackend.Application.Interfaces;

namespace GameBackend.API.Controllers;

[ApiController]
[Route(ApiRoutes.Account.Controller)]
[Authorize]
public class AccountController : ControllerBase
{
    private readonly GameDbContext _context;
    private readonly GameBackend.Application.Interfaces.IRefreshTokenService _refreshTokens;
    private readonly ILobbyService _lobbies;
    private readonly IPresenceTracker _presence;

    public AccountController(GameDbContext context, GameBackend.Application.Interfaces.IRefreshTokenService refreshTokens,
        ILobbyService lobbies, IPresenceTracker presence)
    {
        _context = context;
        _refreshTokens = refreshTokens;
        _lobbies = lobbies;
        _presence = presence;
    }

    // GET /api/account
    [HttpGet]
    public async Task<IActionResult> GetAccount()
    {
        var idString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idString, out var userId)) return Unauthorized();

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return NotFound("User not found");

        return Ok(new
        {
            user.Id,
            user.Email,
            HasPassword = !string.IsNullOrEmpty(user.PasswordHash),
            IsGoogleAccount = !string.IsNullOrEmpty(user.GoogleUid)
        });
    }

    // DELETE /api/account
    [HttpDelete]
    public async Task<IActionResult> DeleteAccount()
    {
        var idString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idString, out var userId)) return Unauthorized();

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return NotFound("User not found");

        await using var transaction = await _context.Database.BeginTransactionAsync();
        var currentLobby = await _lobbies.GetCurrentLobbyByUserAsync(userId);
        if (currentLobby != null) await _lobbies.LeaveLobbyAsync(userId, currentLobby.LobbyCode);
        user.IsActive = false;
        user.DeletionScheduledAt = DateTime.UtcNow.AddDays(7);
        user.CurrentLoginSessionId = Guid.NewGuid();
        await _context.SaveChangesAsync();
        await _refreshTokens.RevokeAllForUserAsync(userId);
        await transaction.CommitAsync();
        await _presence.ReplaceSession(userId.ToString());

        return Ok(new { message = "Account deletion scheduled. You may restore your account before the deadline.", deletionScheduledAt = user.DeletionScheduledAt });
    }
}
