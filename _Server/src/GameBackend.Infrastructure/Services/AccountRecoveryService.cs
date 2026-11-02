using System.Security.Cryptography;
using System.Text;
using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Infrastructure.Services;

public sealed record RecoveryResult(int StatusCode, string Message, string? ResetToken = null, int? ExpiresInSeconds = null, int? RetryAfterSeconds = null);

public sealed class AccountRecoveryService(GameDbContext db, AccountRecoveryStore store,
    RecoveryEmailSender sender, RecoveryEmailQueue emailQueue)
{
    private const string AcceptedMessage = "If this account is eligible, a verification code will be sent to its email address.";
    private const string InvalidMessage = "The recovery code or token is invalid or expired. Please request a new code.";
    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
    private static string Fingerprint(string passwordHash) => Convert.ToHexString(Hash(passwordHash));

    public async Task<RecoveryResult> RequestAsync(string email, CancellationToken ct)
    {
        email = Normalize(email);
        // Check configuration before account lookup to avoid revealing account existence on setup failure.
        if (!sender.IsConfigured)
            return new(503, "Account recovery is temporarily unavailable. Please try again later.");
        var gate = store.Gate(email);
        await gate.WaitAsync(ct);
        try
        {
            var now = DateTimeOffset.UtcNow;
            if (store.Entries.TryGetValue(email, out var old) && now - old.RequestedAt < TimeSpan.FromMinutes(1))
                return new(429, "Please wait before requesting another code.", RetryAfterSeconds: Math.Max(1, (int)Math.Ceiling((old.RequestedAt.AddMinutes(1) - now).TotalSeconds)));
            if (store.Entries.Count >= 10000 && old == null)
                return new(503, "Account recovery is temporarily unavailable. Please try again later.");

            // Take at most two: legacy differently-cased duplicates must never reset an arbitrary account.
            var users = await db.Users.AsNoTracking().Where(u => u.Email.ToLower() == email).Take(2).ToListAsync(ct);
            var user = users.Count == 1 ? users[0] : null;
            var entry = new AccountRecoveryStore.Entry
            {
                RequestedAt = now, ExpiresAt = now.AddMinutes(5),
                UserId = user is { IsActive: true } ? user.Id : null,
                PasswordFingerprint = string.IsNullOrEmpty(user?.PasswordHash) ? null : Fingerprint(user.PasswordHash)
            };
            // Apply the same cooldown to missing/inactive accounts; replace any previous OTP/token.
            store.Entries[email] = entry;
            if (user != null && string.IsNullOrEmpty(user.PasswordHash))
                return new(400, "This Account don't use password");
            if (user is not { IsActive: true })
                return new(200, AcceptedMessage, ExpiresInSeconds: 300, RetryAfterSeconds: 60);

            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var chars = new char[8];
            // Require both a letter and a digit, without introducing predictable positions.
            do
            {
                for (var i = 0; i < chars.Length; i++) chars[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
            } while (!chars.Any(char.IsLetter) || !chars.Any(char.IsDigit));
            var otp = new string(chars);
            entry.OtpHash = Hash(otp);
            if (!emailQueue.TryEnqueue(new(user.Email, email, otp, entry))) entry.OtpHash = null;
            return new(200, AcceptedMessage, ExpiresInSeconds: 300, RetryAfterSeconds: 60);
        }
        finally { gate.Release(); }
    }

    public async Task<RecoveryResult> VerifyAsync(string email, string otp, CancellationToken ct)
    {
        email = Normalize(email);
        var gate = store.Gate(email);
        await gate.WaitAsync(ct);
        try
        {
            if (!TryGetValidEntry(email, out var entry) || entry!.OtpHash == null)
                return new(400, InvalidMessage);
            if (!CryptographicOperations.FixedTimeEquals(entry.OtpHash, Hash(otp.ToUpperInvariant())))
            {
                if (++entry.FailedAttempts >= 5) { entry.OtpHash = null; entry.ResetTokenHash = null; }
                return new(400, InvalidMessage);
            }
            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            entry.OtpHash = null;
            entry.ResetTokenHash = Hash(token);
            entry.ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5);
            entry.FailedAttempts = 0;
            return new(200, "Code verified. You can now reset your password.", token, 300);
        }
        finally { gate.Release(); }
    }

    public async Task<RecoveryResult> ResetAsync(string email, string resetToken, string newPassword, CancellationToken ct)
    {
        if (Encoding.UTF8.GetByteCount(newPassword) > 72 || string.IsNullOrWhiteSpace(newPassword))
            return new(400, "Password must contain at least 8 characters and at most 72 UTF-8 bytes.");
        email = Normalize(email);
        var gate = store.Gate(email);
        await gate.WaitAsync(ct);
        try
        {
            if (!TryGetValidEntry(email, out var entry) || entry!.ResetTokenHash == null)
                return new(400, InvalidMessage);
            if (!CryptographicOperations.FixedTimeEquals(entry.ResetTokenHash, Hash(resetToken)))
            {
                if (++entry.FailedAttempts >= 5) entry.ResetTokenHash = null;
                return new(400, InvalidMessage);
            }

            // Conditional update prevents resetting a changed password and concurrent token reuse.
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == entry.UserId && u.IsActive, ct);
            if (user == null || string.IsNullOrEmpty(user.PasswordHash) || Fingerprint(user.PasswordHash) != entry.PasswordFingerprint)
            {
                store.Entries.TryRemove(email, out _);
                return new(400, InvalidMessage);
            }
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            var sessionId = Guid.NewGuid();
            var updated = await db.Users.Where(u => u.Id == user.Id && u.IsActive && u.PasswordHash == user.PasswordHash)
                .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.PasswordHash, passwordHash)
                    .SetProperty(u => u.CurrentLoginSessionId, sessionId), ct);
            if (updated != 1) return new(400, InvalidMessage);
            await db.RefreshTokens.Where(t => t.UserId == user.Id && !t.IsRevoked)
                .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.IsRevoked, true), ct);
            await transaction.CommitAsync(ct);
            store.Entries.TryRemove(email, out _);
            return new(200, "Password reset successfully. Please sign in with your new password.");
        }
        finally { gate.Release(); }
    }

    private bool TryGetValidEntry(string email, out AccountRecoveryStore.Entry? entry)
    {
        if (store.Entries.TryGetValue(email, out entry) && entry.ExpiresAt > DateTimeOffset.UtcNow)
            return true;
        store.Entries.TryRemove(email, out _);
        entry = null;
        return false;
    }
}
