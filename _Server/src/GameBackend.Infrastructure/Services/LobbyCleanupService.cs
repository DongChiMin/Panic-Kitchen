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
            await Task.Delay(ScanInterval, stoppingToken);
            await CleanupExpiredLobbiesAsync();
        }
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

