using GameBackend.Application.Interfaces;
using GameBackend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.API.Controllers;

public sealed class RestoreAccountRequest
{
    public string? Email { get; set; }
    public string? Password { get; set; }
    public string? GoogleIdToken { get; set; }
}

[ApiController]
[AllowAnonymous]
[Route("api/account/restore")]
[EnableRateLimiting("account-recovery")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountRestoreController(GameDbContext db, IServiceProvider services) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Restore([FromBody] RestoreAccountRequest request, CancellationToken cancellationToken)
    {
        var google = !string.IsNullOrWhiteSpace(request.GoogleIdToken);
        var password = !string.IsNullOrWhiteSpace(request.Email) && !string.IsNullOrEmpty(request.Password);
        if (google == password || (google && (request.Email != null || request.Password != null)))
            return BadRequest(new { message = "Provide either email and password or a Google ID token." });

        var now = DateTime.UtcNow;
        Guid userId;
        string? originalPasswordHash = null;
        string? originalGoogleUid = null;
        if (google)
        {
            try
            {
                var identity = await services.GetRequiredService<IFirebaseAuthService>().VerifyIdTokenAsync(request.GoogleIdToken!);
                if (string.IsNullOrWhiteSpace(identity.Uid)) return Invalid();
                originalGoogleUid = identity.Uid;
                var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(
                    u => u.GoogleUid == originalGoogleUid && !u.IsActive && u.DeletionScheduledAt > now, cancellationToken);
                if (user == null) return Invalid();
                userId = user.Id;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch { return Invalid(); }
        }
        else
        {
            var email = request.Email!.Trim().ToLowerInvariant();
            var users = await db.Users.AsNoTracking().Where(u => u.Email.ToLower() == email).Take(2).ToListAsync(cancellationToken);
            if (users.Count != 1 || users[0].IsActive || users[0].DeletionScheduledAt <= now ||
                users[0].DeletionScheduledAt == null || string.IsNullOrEmpty(users[0].PasswordHash)) return Invalid();
            originalPasswordHash = users[0].PasswordHash;
            try { if (!BCrypt.Net.BCrypt.Verify(request.Password, originalPasswordHash)) return Invalid(); }
            catch (BCrypt.Net.SaltParseException) { return Invalid(); }
            userId = users[0].Id;
        }

        // A conditional update arbitrates with cleanup and checks the deadline again after verification.
        var currentTime = DateTime.UtcNow;
        var query = db.Users.Where(u => u.Id == userId && !u.IsActive && u.DeletionScheduledAt > currentTime);
        query = google ? query.Where(u => u.GoogleUid == originalGoogleUid) : query.Where(u => u.PasswordHash == originalPasswordHash);
        var updated = await query.ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, true)
            .SetProperty(u => u.DeletionScheduledAt, (DateTime?)null)
            .SetProperty(u => u.CurrentLoginSessionId, Guid.NewGuid()), cancellationToken);
        return updated == 1 ? Ok(new { message = "Account restored. Please sign in." }) : Invalid();
    }

    private IActionResult Invalid() => BadRequest(new { message = "Unable to restore account. Check your credentials and recovery deadline." });
}
