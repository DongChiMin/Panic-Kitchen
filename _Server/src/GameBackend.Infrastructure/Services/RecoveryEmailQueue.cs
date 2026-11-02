using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GameBackend.Infrastructure.Services;

/// <summary>Keep SMTP latency out of public responses so it cannot identify registered emails.</summary>
public sealed class RecoveryEmailQueue(AccountRecoveryStore store, RecoveryEmailSender sender,
    ILogger<RecoveryEmailQueue> logger) : BackgroundService
{
    internal sealed record Delivery(string Email, string Key, string Otp, AccountRecoveryStore.Entry Entry);
    private readonly Channel<Delivery> queue = Channel.CreateBounded<Delivery>(new BoundedChannelOptions(32)
    {
        FullMode = BoundedChannelFullMode.Wait, SingleWriter = false, SingleReader = false
    });

    internal bool TryEnqueue(Delivery delivery) => queue.Writer.TryWrite(delivery);

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(Enumerable.Range(0, 4).Select(_ => DeliverAsync(stoppingToken)));

    private async Task DeliverAsync(CancellationToken ct)
    {
        try
        {
            await foreach (var delivery in queue.Reader.ReadAllAsync(ct))
            {
                var gate = store.Gate(delivery.Key);
                await gate.WaitAsync(ct);
                try
                {
                    if (!store.Entries.TryGetValue(delivery.Key, out var current) ||
                        !ReferenceEquals(current, delivery.Entry) || current.ExpiresAt <= DateTimeOffset.UtcNow)
                        continue;
                }
                finally { gate.Release(); }
                try { await sender.SendAsync(delivery.Email, delivery.Otp, delivery.Entry.RequestedAt, delivery.Entry.ExpiresAt, ct); }
                catch (Exception ex)
                {
                    await gate.WaitAsync(ct);
                    try
                    {
                        if (store.Entries.TryGetValue(delivery.Key, out var current) && ReferenceEquals(current, delivery.Entry))
                            current.OtpHash = null;
                    }
                    finally { gate.Release(); }
                    logger.LogWarning("Recovery email delivery failed ({FailureType}).", ex.GetType().Name);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
    }
}
