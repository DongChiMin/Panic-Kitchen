using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.API.Services;

/// <summary>
/// Quên mật khẩu bằng mã OTP 6 số gửi qua email.
/// Mã lưu trong bộ nhớ (singleton, không cần migration DB): hết hạn sau 10 phút, tối đa 5 lần nhập sai, 60s mới gửi lại.
/// Restart server thì mã đang chờ mất — người dùng chỉ cần bấm gửi lại.
/// SMTP cấu hình bằng env SMTP_HOST/SMTP_PORT/SMTP_USER/SMTP_PASS/SMTP_FROM (Gmail: smtp.gmail.com:587 + App Password).
/// Chưa cấu hình SMTP: in mã ra console của server để nhóm test được (docker compose logs -f api).
/// </summary>
public sealed class PasswordResetService
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
    private const int MaxAttempts = 5;

    private sealed class Entry
    {
        public string CodeHash = string.Empty;
        public DateTime ExpiresAt;
        public DateTime SentAt;
        public int Attempts;
    }

    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly IConfiguration _config;
    private readonly ILogger<PasswordResetService> _logger;

    public PasswordResetService(IConfiguration config, ILogger<PasswordResetService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public enum RequestResult { Sent, NotFound, GoogleOnly, Cooldown, MailFailed }

    public async Task<RequestResult> RequestCodeAsync(GameDbContext db, string email)
    {
        email = email.Trim();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
        if (user == null) return RequestResult.NotFound;
        if (string.IsNullOrEmpty(user.PasswordHash)) return RequestResult.GoogleOnly;

        if (_entries.TryGetValue(email, out var existing) && DateTime.UtcNow - existing.SentAt < ResendCooldown)
            return RequestResult.Cooldown;

        string code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        _entries[email] = new Entry
        {
            CodeHash = BCrypt.Net.BCrypt.HashPassword(code),
            ExpiresAt = DateTime.UtcNow + CodeLifetime,
            SentAt = DateTime.UtcNow,
        };

        return await SendMailAsync(email, code) ? RequestResult.Sent : RequestResult.MailFailed;
    }

    public enum ResetResult { Ok, InvalidCode, Expired, TooManyAttempts, WeakPassword, NotFound }

    public async Task<ResetResult> ResetAsync(GameDbContext db, string email, string code, string newPassword)
    {
        email = email.Trim();
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6) return ResetResult.WeakPassword;
        if (!_entries.TryGetValue(email, out var entry)) return ResetResult.InvalidCode;
        if (DateTime.UtcNow > entry.ExpiresAt) { _entries.TryRemove(email, out _); return ResetResult.Expired; }
        if (entry.Attempts >= MaxAttempts) { _entries.TryRemove(email, out _); return ResetResult.TooManyAttempts; }

        if (string.IsNullOrWhiteSpace(code) || !BCrypt.Net.BCrypt.Verify(code.Trim(), entry.CodeHash))
        {
            entry.Attempts++;
            return ResetResult.InvalidCode;
        }

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
        if (user == null) return ResetResult.NotFound;

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        // Đăng xuất mọi phiên cũ (refresh token) sau khi đặt lại mật khẩu.
        var tokens = await db.RefreshTokens.Where(t => t.UserId == user.Id && !t.IsRevoked).ToListAsync();
        foreach (var token in tokens) token.IsRevoked = true;
        await db.SaveChangesAsync();
        _entries.TryRemove(email, out _);
        return ResetResult.Ok;
    }

    private async Task<bool> SendMailAsync(string email, string code)
    {
        string? host = _config["SMTP_HOST"];
        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogWarning("[PasswordReset] SMTP chưa cấu hình — mã đặt lại mật khẩu cho {Email}: {Code}", email, code);
            return true;
        }

        try
        {
            int port = int.TryParse(_config["SMTP_PORT"], out var p) ? p : 587;
            string user = _config["SMTP_USER"] ?? string.Empty;
            string from = _config["SMTP_FROM"] ?? user;
            using var client = new SmtpClient(host, port)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(user, _config["SMTP_PASS"] ?? string.Empty),
            };
            using var message = new MailMessage(from, email)
            {
                Subject = "Panic Kitchen - Password reset code",
                Body = $"Your Panic Kitchen password reset code is: {code}\n\nThe code expires in 10 minutes. " +
                       "If you did not request this, you can ignore this email.",
            };
            await client.SendMailAsync(message);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[PasswordReset] Gửi mail tới {Email} thất bại", email);
            _entries.TryRemove(email, out _);
            return false;
        }
    }
}
