using GameBackend.API.Constants;
using GameBackend.Application.DTOs.Auth;
using GameBackend.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GameBackend.API.Controllers;

[ApiController]
[Route(ApiRoutes.Auth.Controller)]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost(ApiRoutes.Auth.Register)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        try
        {
            var response = await _authService.RegisterAsync(request);
            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost(ApiRoutes.Auth.Login)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            var response = await _authService.LoginAsync(request);
            return Ok(response);
        }
        catch (Exception ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPost(ApiRoutes.Auth.Google)]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest request)
    {
        try
        {
            var response = await _authService.GoogleLoginAsync(request);
            return Ok(response);
        }
        catch (Exception ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPost(ApiRoutes.Auth.Refresh)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
    {
        try
        {
            var response = await _authService.RefreshTokenAsync(request.RefreshToken);
            return Ok(response);
        }
        catch (Exception ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    public sealed class ForgotPasswordRequest
    {
        public string Email { get; set; } = string.Empty;
    }

    public sealed class ResetPasswordRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    // POST /api/auth/forgot-password — gửi mã 6 số qua email. Email không tồn tại vẫn trả OK (không lộ tài khoản).
    [HttpPost(ApiRoutes.Auth.ForgotPassword)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request,
        [FromServices] GameBackend.API.Services.PasswordResetService resetService,
        [FromServices] GameBackend.Infrastructure.Persistence.GameDbContext db)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
            return BadRequest(new { message = "Please enter a valid email." });

        var result = await resetService.RequestCodeAsync(db, request.Email);
        return result switch
        {
            GameBackend.API.Services.PasswordResetService.RequestResult.GoogleOnly =>
                BadRequest(new { message = "This account signs in with Google. Please use Google login." }),
            GameBackend.API.Services.PasswordResetService.RequestResult.Cooldown =>
                BadRequest(new { message = "A code was just sent. Please wait a minute before requesting again." }),
            GameBackend.API.Services.PasswordResetService.RequestResult.MailFailed =>
                StatusCode(503, new { message = "Couldn't send the email right now. Please try again later." }),
            _ => Ok(new { message = "If this email is registered, a reset code has been sent." })
        };
    }

    // POST /api/auth/reset-password — đổi mật khẩu bằng mã vừa nhận.
    [HttpPost(ApiRoutes.Auth.ResetPassword)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request,
        [FromServices] GameBackend.API.Services.PasswordResetService resetService,
        [FromServices] GameBackend.Infrastructure.Persistence.GameDbContext db)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { message = "Email is required." });

        var result = await resetService.ResetAsync(db, request.Email, request.Code, request.NewPassword);
        return result switch
        {
            GameBackend.API.Services.PasswordResetService.ResetResult.Ok => Ok(new { message = "Password has been reset. Please log in." }),
            GameBackend.API.Services.PasswordResetService.ResetResult.WeakPassword => BadRequest(new { message = "New password must be at least 6 characters" }),
            GameBackend.API.Services.PasswordResetService.ResetResult.Expired => BadRequest(new { message = "The code has expired. Please request a new one." }),
            GameBackend.API.Services.PasswordResetService.ResetResult.TooManyAttempts => BadRequest(new { message = "Too many wrong attempts. Please request a new code." }),
            _ => BadRequest(new { message = "Invalid code." })
        };
    }

    [HttpGet(ApiRoutes.Auth.OAuthSuccess)]
    public IActionResult OAuthSuccess()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Pages", "oauth-success.html");
        if (!System.IO.File.Exists(path))
            return NotFound("Success page not found.");
        return PhysicalFile(path, "text/html; charset=utf-8");
    }
}
