using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using GameBackend.Application.DTOs.Auth;
using GameBackend.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using GameBackend.Infrastructure.Persistence;
using GameBackend.Domain.Entities;
using Microsoft.EntityFrameworkCore;

// Focused checks of recovery state/security without sending mail or modifying any database.
var store = new AccountRecoveryStore();
var sender = new RecoveryEmailSender(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
{
    ["SMTP_HOST"] = "smtp.example.com", ["SMTP_USERNAME"] = "sender@example.com",
    ["SMTP_PASSWORD"] = "test-only", ["SMTP_FROM_EMAIL"] = "sender@example.com"
}).Build());
var queue = new RecoveryEmailQueue(store, sender, NullLogger<RecoveryEmailQueue>.Instance);
var service = new AccountRecoveryService(null!, store, sender, queue);
const string email = "player@example.com";
const string otp = "A1B2C3D4";
var passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException("FAILED: " + name);
    passed++;
    Console.WriteLine("PASS: " + name);
}
AccountRecoveryStore.Entry Seed()
{
    var entry = new AccountRecoveryStore.Entry
    {
        UserId = Guid.NewGuid(), RequestedAt = DateTimeOffset.UtcNow,
        ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5), OtpHash = SHA256.HashData(Encoding.UTF8.GetBytes(otp))
    };
    store.Entries[email] = entry;
    return entry;
}

Check((await service.VerifyAsync(email, otp, default)).StatusCode == 400, "Missing OTP rejected");
var expired = Seed();
expired.ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(-1);
Check((await service.VerifyAsync(email, otp, default)).StatusCode == 400 && !store.Entries.ContainsKey(email), "Expired OTP rejected and removed");
Seed();
for (var i = 0; i < 5; i++) await service.VerifyAsync(email, "ZZZZZZZ1", default);
Check((await service.VerifyAsync(email, otp, default)).StatusCode == 400, "Five failures invalidate a correct OTP");
var valid = Seed();
var verified = await service.VerifyAsync(" PLAYER@EXAMPLE.COM ", otp.ToLowerInvariant(), default);
Check(verified.StatusCode == 200 && verified.ResetToken?.Length == 64, "Normalized email and case-insensitive OTP yield a reset token");
Check(valid.OtpHash == null && valid.ResetTokenHash != null && verified.ExpiresInSeconds == 300, "Verification consumes OTP and retains only reset token hash");
Check((await service.VerifyAsync(email, otp, default)).StatusCode == 400, "Consumed OTP cannot be replayed");
for (var i = 0; i < 5; i++) await service.ResetAsync(email, new string('0', 64), "Password123", default);
Check(valid.ResetTokenHash == null, "Five incorrect tokens disable reset authorization");
Seed();
var concurrent = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => service.VerifyAsync(email, otp, default)));
Check(concurrent.Count(r => r.StatusCode == 200) == 1, "Concurrent verification permits exactly one success");
Seed();
var throttled = await service.RequestAsync(email, default);
Check(throttled.StatusCode == 429 && throttled.RetryAfterSeconds is > 0 and <= 60, "Repeated request respects cooldown");
// A fake/missing account also has an entry for cooldown enforcement.
store.Entries[email] = new AccountRecoveryStore.Entry { RequestedAt = DateTimeOffset.UtcNow, ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5) };
Check((await service.RequestAsync(email, default)).StatusCode == 429, "Cooldown also applies to missing accounts");
var noSmtp = new RecoveryEmailSender(new ConfigurationBuilder().Build());
var unavailable = new AccountRecoveryService(null!, store, noSmtp, queue);
Check((await unavailable.RequestAsync(email, default)).StatusCode == 503, "Missing SMTP returns generic unavailable before database lookup");
var tokenExpiry = Seed();
await service.VerifyAsync(email, otp, default);
tokenExpiry.ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(-1);
Check((await service.ResetAsync(email, verified.ResetToken!, "Password123", default)).StatusCode == 400 && !store.Entries.ContainsKey(email), "Expired reset authorization rejected and removed");
Check((await service.ResetAsync(email, new string('0', 64), new string('界', 30), default)).StatusCode == 400, "BCrypt UTF-8 byte limit enforced");
var request = new ResetRecoveryPasswordRequest { Email = email, ResetToken = new string('A', 64), NewPassword = "Password123", ConfirmPassword = "Different123" };
Check(!Validator.TryValidateObject(request, new ValidationContext(request), new List<ValidationResult>(), true), "Mismatched confirmation rejected by request validation");
var template = RecoveryEmailTemplate.Create("<player>@example.com", otp, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(5));
Check(template.Html.Contains("&lt;player&gt;") && !template.Html.Contains("<player>"), "Email template escapes account HTML");
Check(template.Text.Contains("\n\n" + otp + "\n\n") && template.Html.Contains("32px monospace"), "OTP has separate copyable text and prominent HTML");
await using var db = new GameDbContext(new DbContextOptionsBuilder<GameDbContext>()
    .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
db.Users.AddRange(new User { Email = email, PasswordHash = "test-hash" },
    new User { Email = "google@example.com", GoogleUid = "google-only" },
    new User { Email = "inactive@example.com", PasswordHash = "test-hash", IsActive = false });
await db.SaveChangesAsync();
var requests = new AccountRecoveryService(db, store, sender, queue);
store.Entries.Clear();
var accepted = await requests.RequestAsync(email, default);
var firstHash = store.Entries[email].OtpHash;
Check(accepted.StatusCode == 200 && firstHash?.Length == 32, "Eligible account creates only an OTP hash and queues delivery");
var missing = await requests.RequestAsync("missing@example.com", default);
var inactive = await requests.RequestAsync("inactive@example.com", default);
Check(missing == accepted && inactive == accepted, "Missing and inactive accounts get identical public responses");
Check((await requests.RequestAsync("google@example.com", default)).Message == "This Account don't use password", "Google-only account gets requested exception message");
store.Entries[email] = new AccountRecoveryStore.Entry
{
    RequestedAt = DateTimeOffset.UtcNow.AddSeconds(-61), ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(4),
    OtpHash = firstHash, ResetTokenHash = SHA256.HashData(Encoding.UTF8.GetBytes("old-token"))
};
await requests.RequestAsync(email, default);
Check(!store.Entries[email].OtpHash!.SequenceEqual(firstHash!) && store.Entries[email].ResetTokenHash == null,
    "Resend after cooldown replaces OTP and removes previous reset authorization");
db.Users.Add(new User { Email = "PLAYER@example.com", PasswordHash = "another-hash" });
await db.SaveChangesAsync();
store.Entries.TryRemove(email, out _);
Check((await requests.RequestAsync(email, default)) == accepted && store.Entries[email].OtpHash == null,
    "Ambiguous legacy email duplicates are never eligible for reset");
await store.StartAsync(default);
store.Entries[email] = new AccountRecoveryStore.Entry { ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(-1) };
await Task.Delay(TimeSpan.FromSeconds(6));
Check(!store.Entries.ContainsKey(email), "Background cleanup removes idle expired entries");
await store.StopAsync(default);
store.Dispose();
Console.WriteLine($"All {passed} recovery checks passed.");
