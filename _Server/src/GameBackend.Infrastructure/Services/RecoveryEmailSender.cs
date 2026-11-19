using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace GameBackend.Infrastructure.Services;

public sealed class RecoveryEmailSender(IConfiguration configuration)
{
    public bool IsConfigured => new[] { "SMTP_HOST", "SMTP_USERNAME", "SMTP_PASSWORD", "SMTP_FROM_EMAIL" }
        .All(key => !string.IsNullOrWhiteSpace(configuration[key]));

    public async Task SendAsync(string email, string otp, DateTimeOffset requestedAt,
        DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        if (!IsConfigured) throw new InvalidOperationException("SMTP is not configured.");
        var content = RecoveryEmailTemplate.Create(email, otp, requestedAt, expiresAt);
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(configuration["SMTP_FROM_NAME"] ?? "Panic Kitchen", configuration["SMTP_FROM_EMAIL"]!));
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = content.Subject;
        message.Body = new BodyBuilder { TextBody = content.Text, HtmlBody = content.Html }.ToMessageBody();

        var security = configuration["SMTP_SECURITY"] ?? "StartTls";
        var mode = security switch
        {
            "StartTls" => SecureSocketOptions.StartTls,
            "SslOnConnect" => SecureSocketOptions.SslOnConnect,
            _ => throw new InvalidOperationException("SMTP_SECURITY must be StartTls or SslOnConnect.")
        };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        using var client = new SmtpClient { Timeout = 15000 };
        await client.ConnectAsync(configuration["SMTP_HOST"]!, int.Parse(configuration["SMTP_PORT"] ?? "587"), mode, timeout.Token);
        await client.AuthenticateAsync(configuration["SMTP_USERNAME"]!, configuration["SMTP_PASSWORD"]!, timeout.Token);
        await client.SendAsync(message, timeout.Token);
        // Delivery has succeeded. A disconnect failure must not invalidate the delivered code.
        try { await client.DisconnectAsync(true, timeout.Token); }
        catch { /* Disposing the client closes the connection. */ }
    }
}
