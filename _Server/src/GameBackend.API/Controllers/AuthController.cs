using GameBackend.API.Constants;
using GameBackend.Application.DTOs.Auth;
using GameBackend.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using GameBackend.API.Hubs;
using GameBackend.Application.DTOs.Lobby;
using GameBackend.Application.Exceptions;

namespace GameBackend.API.Controllers;

[ApiController]
[Route(ApiRoutes.Auth.Controller)]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IHubContext<PresenceHub> _hub;
    private readonly IPresenceTracker _presence;

    public AuthController(IAuthService authService, IHubContext<PresenceHub> hub, IPresenceTracker presence)
    {
        _authService = authService;
        _hub = hub;
        _presence = presence;
    }

    [HttpPost(ApiRoutes.Auth.Register)]
    [EnableRateLimiting("auth")]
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
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            var response = await _authService.LoginAsync(request);
            await NotifyPreviousLoginAsync(response.UserId);
            return Ok(response);
        }
        catch (AccountPendingDeletionException)
        {
            return StatusCode(403, new { message = "Account is deactivated and can be restored.", code = "account_pending_deletion" });
        }
        catch (Exception ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPost(ApiRoutes.Auth.Google)]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest request)
    {
        try
        {
            var response = await _authService.GoogleLoginAsync(request);
            await NotifyPreviousLoginAsync(response.UserId);
            return Ok(response);
        }
        catch (AccountPendingDeletionException)
        {
            return StatusCode(403, new { message = "Account is deactivated and can be restored.", code = "account_pending_deletion" });
        }
        catch (Exception ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPost(ApiRoutes.Auth.Refresh)]
    [EnableRateLimiting("auth")]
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

    [HttpGet(ApiRoutes.Auth.OAuthSuccess)]
    public IActionResult OAuthSuccess()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Pages", "oauth-success.html");
        if (!System.IO.File.Exists(path))
            return NotFound("Success page not found.");
        return PhysicalFile(path, "text/html; charset=utf-8");
    }

    private async Task NotifyPreviousLoginAsync(Guid userId)
    {
        await _presence.ReplaceSession(userId.ToString());
        await _hub.Clients.User(userId.ToString()).SendAsync("ReceiveServerNotification", new ServerNotificationDto
        {
            Title = ServerNotificationTitle.SignedInElsewhere,
            Body = "Your account was signed in on another device. You have been signed out."
        });
    }
}
