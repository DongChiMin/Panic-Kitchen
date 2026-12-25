using GameBackend.Domain.Enums;
using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GameBackend.Infrastructure.Services;

public class LobbyCleanupService : BackgroundService
{
    private static readonly TimeSpan ScanInterval    = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan HeartbeatTimeout = TimeSpan.FromSeconds(45);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<LobbyCleanupService> _logger;

    public LobbyCleanupService(IServiceScopeFactory scopeFactory, ILogger<LobbyCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger       = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(ScanInterval, stoppingToken);
                await CleanupExpiredLobbiesAsync();
                await CleanupExpiredRecoveriesAsync();
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lobby cleanup iteration failed; will retry next cycle.");
            }
        }
    }

    private async Task CleanupExpiredRecoveriesAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameDbContext>();
        var now = DateTime.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync();
        var expired = await db.Users.FromSqlInterpolated($"SELECT * FROM \"Users\" WHERE \"RecoveryExpiresAt\" <= {now} FOR UPDATE SKIP LOCKED").ToListAsync();
        foreach (var user in expired)
        {
            var code = user.RecoveryLobbyCode;
            user.RecoveryLobbyCode = null;
            user.RecoveryExpiresAt = null;
            if (code == null) continue;
            var lobby = await db.Lobbies.Include(l => l.Members).FirstOrDefaultAsync(l => l.Id == code);
            if (lobby == null || lobby.Status == LobbyStatus.Inactive) continue;
            if (lobby.HostUserId == user.Id)
            {
                db.LobbyMembers.RemoveRange(lobby.Members);
                lobby.Status = LobbyStatus.Inactive;
                lobby.RelayJoinCode = null;
            }
            else
            {
                var member = lobby.Members.FirstOrDefault(m => m.UserId == user.Id);
                if (member != null) db.LobbyMembers.Remove(member);
            }
        }
        if (expired.Count != 0) await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private async Task CleanupExpiredLobbiesAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameDbContext>();

        var cutoff = DateTime.UtcNow - HeartbeatTimeout;

        var expired = await db.Lobbies
            .Include(l => l.Members)
            .Where(l => l.Status != LobbyStatus.Inactive && l.LastHeartbeatAt < cutoff)
            .ToListAsync();

        if (expired.Count == 0) return;

        foreach (var lobby in expired)
        {
            db.LobbyMembers.RemoveRange(lobby.Members);
            lobby.Status        = LobbyStatus.Inactive;
            lobby.RelayJoinCode = null;
            lobby.UpdatedAt     = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
        _logger.LogInformation("Dọn {Count} phòng hết hạn heartbeat.", expired.Count);
    }
}

