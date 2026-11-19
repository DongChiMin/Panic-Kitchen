using GameBackend.Application.DTOs.Auth;
using GameBackend.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GameBackend.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/auth/password-recovery")]
[EnableRateLimiting("account-recovery")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountRecoveryController(AccountRecoveryService recovery,
    ILogger<AccountRecoveryController> logger) : ControllerBase
{
    [HttpPost("request-otp")]
    public Task<IActionResult> RequestOtp(RecoveryEmailRequest request, CancellationToken ct) =>
        ExecuteAsync(() => recovery.RequestAsync(request.Email, ct));

    [HttpPost("verify-otp")]
    public Task<IActionResult> VerifyOtp(VerifyRecoveryOtpRequest request, CancellationToken ct) =>
        ExecuteAsync(() => recovery.VerifyAsync(request.Email, request.Otp, ct));

    [HttpPost("reset-password")]
    public Task<IActionResult> ResetPassword(ResetRecoveryPasswordRequest request, CancellationToken ct) =>
        ExecuteAsync(() => recovery.ResetAsync(request.Email, request.ResetToken, request.NewPassword, ct));

    private async Task<IActionResult> ExecuteAsync(Func<Task<RecoveryResult>> action)
    {
        try
        {
            var result = await action();
            if (result.RetryAfterSeconds.HasValue && result.StatusCode == 429)
                Response.Headers.RetryAfter = result.RetryAfterSeconds.Value.ToString();
            return StatusCode(result.StatusCode, new
            {
                message = result.Message, resetToken = result.ResetToken,
                expiresInSeconds = result.ExpiresInSeconds, retryAfterSeconds = result.RetryAfterSeconds
            });
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            logger.LogError("Account recovery failed ({FailureType}).", ex.GetType().Name);
            return StatusCode(503, new { message = "Account recovery is temporarily unavailable. Please try again later." });
        }
    }
}
