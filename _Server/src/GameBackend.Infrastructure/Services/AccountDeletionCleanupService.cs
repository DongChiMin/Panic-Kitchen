using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GameBackend.Infrastructure.Services;

public sealed class AccountDeletionCleanupService(IServiceScopeFactory scopes, ILogger<AccountDeletionCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await DeleteExpiredAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Failed to clean up scheduled account deletions; will retry."); }
            try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }

    internal async Task DeleteExpiredAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var expired = await db.Users.FromSqlInterpolated($"SELECT * FROM \"Users\" WHERE NOT \"IsActive\" AND \"DeletionScheduledAt\" <= {now} ORDER BY \"DeletionScheduledAt\" LIMIT 100 FOR UPDATE SKIP LOCKED")
            .ToListAsync(cancellationToken);
        if (expired.Count > 0)
        {
            var ids = expired.Select(u => u.Id).ToArray();
            // Receiver FK is RESTRICT; remove both sides before user deletion. Remaining FKs cascade.
            await db.FriendRequests.Where(r => ids.Contains(r.SenderId) || ids.Contains(r.ReceiverId)).ExecuteDeleteAsync(cancellationToken);
            db.Users.RemoveRange(expired);
            await db.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        if (expired.Count > 0) logger.LogInformation("Deleted {Count} accounts past their recovery deadline.", expired.Count);
    }
}
