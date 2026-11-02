using System.Collections.Concurrent;
using Microsoft.Extensions.Hosting;

namespace GameBackend.Infrastructure.Services;

/// <summary>Single-instance ephemeral storage. Never persists codes or reset tokens.</summary>
public sealed class AccountRecoveryStore : BackgroundService
{
    internal sealed class Entry
    {
        public DateTimeOffset RequestedAt { get; init; }
        public DateTimeOffset ExpiresAt { get; set; }
        public Guid? UserId { get; init; }
        public string? PasswordFingerprint { get; init; }
        public byte[]? OtpHash { get; set; }
        public byte[]? ResetTokenHash { get; set; }
        public int FailedAttempts { get; set; }
    }

    internal ConcurrentDictionary<string, Entry> Entries { get; } = new();
    private readonly SemaphoreSlim[] gates = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
    internal SemaphoreSlim Gate(string email) => gates[(uint)StringComparer.Ordinal.GetHashCode(email) % (uint)gates.Length];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                foreach (var email in Entries.Keys)
                {
                    var gate = Gate(email);
                    await gate.WaitAsync(stoppingToken);
                    try
                    {
                        if (Entries.TryGetValue(email, out var entry) && entry.ExpiresAt <= DateTimeOffset.UtcNow)
                            Entries.TryRemove(email, out _);
                    }
                    finally { gate.Release(); }
                }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
