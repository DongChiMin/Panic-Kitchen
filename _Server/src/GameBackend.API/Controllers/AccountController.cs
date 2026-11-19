using GameBackend.API.Constants;
using GameBackend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GameBackend.API.Controllers;

[ApiController]
[Route(ApiRoutes.Account.Controller)]
[Authorize]
public class AccountController : ControllerBase
{
    private readonly GameDbContext _context;
    private readonly GameBackend.Application.Interfaces.IRefreshTokenService _refreshTokens;

    public AccountController(GameDbContext context, GameBackend.Application.Interfaces.IRefreshTokenService refreshTokens)
    {
        _context = context;
        _refreshTokens = refreshTokens;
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
        user.IsActive = false;
        await _context.SaveChangesAsync();
        await _refreshTokens.RevokeAllForUserAsync(userId);
        await transaction.CommitAsync();

        return Ok(new { message = "Account deleted successfully" });
    }
}
