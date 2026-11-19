using System.Net;

namespace GameBackend.Infrastructure.Services;

/// <summary>All recovery email wording and formatting live here.</summary>
public static class RecoveryEmailTemplate
{
    public static (string Subject, string Text, string Html) Create(
        string email, string otp, DateTimeOffset requestedAt, DateTimeOffset expiresAt)
    {
        var text = $"""
            Panic Kitchen - Account recovery

            Account: {email}
            Requested at: {requestedAt:yyyy-MM-dd HH:mm:ss} UTC

            Your verification code:

            {otp}

            Expires at: {expiresAt:yyyy-MM-dd HH:mm:ss} UTC (5 minutes).
            Only the most recently requested code will work. Do not share this code.
            If you did not request this, you can ignore this email.
            """;
        var html = $"""
            <!doctype html><html lang="en"><body style="font-family:Arial,sans-serif;color:#222;background:#f5f5f5;padding:24px">
            <div style="max-width:560px;margin:auto;background:white;padding:32px;border-radius:12px">
            <h1 style="font-size:24px">Panic Kitchen</h1><h2>Account recovery</h2>
            <p>Account: <strong>{WebUtility.HtmlEncode(email)}</strong></p>
            <p>Requested at: {requestedAt:yyyy-MM-dd HH:mm:ss} UTC</p>
            <p>Your verification code:</p>
            <div style="margin:28px 0;padding:20px;background:#eef2ff;text-align:center;font: bold 32px monospace;user-select:all">{otp}</div>
            <p>Expires at: <strong>{expiresAt:yyyy-MM-dd HH:mm:ss} UTC</strong> (5 minutes).</p>
            <p>Only the most recently requested code will work. Do not share this code.</p>
            <p>If you did not request this, you can ignore this email.</p>
            </div></body></html>
            """;
        return ("Panic Kitchen - Account recovery code", text, html);
    }
}
