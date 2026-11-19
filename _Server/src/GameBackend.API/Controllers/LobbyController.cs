using GameBackend.API.Constants;
using GameBackend.API.Hubs;
using GameBackend.Application.DTOs.Lobby;
using GameBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.API.Controllers;

[ApiController]
[Route(ApiRoutes.Lobby.Controller)]
[Authorize]
public class LobbyController : ControllerBase
{
    private readonly ILobbyService _lobbyService;
    private readonly IHubContext<PresenceHub> _hub;
    private readonly IJoinRequestService _joinRequests;
    private readonly GameDbContext _db;

    public LobbyController(ILobbyService lobbyService, IHubContext<PresenceHub> hub, IJoinRequestService joinRequests, GameDbContext db)
    {
        _lobbyService = lobbyService;
        _hub = hub;
        _joinRequests = joinRequests;
        _db = db;
    }

    [HttpPost("{code}/confirm-recovery")]
    public async Task<IActionResult> ConfirmRecovery([FromRoute] string code)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();
        var now = DateTime.UtcNow;
        var updated = await _db.Users
            .Where(u => u.Id == userId && u.RecoveryLobbyCode == code && u.RecoveryExpiresAt > now)
            .Where(u => _db.LobbyMembers.Any(m => m.UserId == u.Id && m.LobbyId == code && m.Lobby.Status == GameBackend.Domain.Enums.LobbyStatus.Pending && m.Lobby.HostUserId != u.Id))
            .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.RecoveryLobbyCode, (string?)null)
                .SetProperty(u => u.RecoveryExpiresAt, (DateTime?)null));
        return updated == 1 ? Ok() : Conflict(new { Message = "Lobby recovery expired or unavailable." });
    }

    private Guid? GetUserId()
    {
        var idString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idString, out var id) ? id : null;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateLobbyRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        try
        {
            var result = await _lobbyService.CreateLobbyAsync(userId.Value, request);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }

    [HttpPost(ApiRoutes.Lobby.Join)]
    public async Task<IActionResult> Join([FromBody] JoinLobbyRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        // Chỉ vào được khi host đã đồng ý, đã có lời mời hợp lệ, hoặc đã là thành viên.
        if (!await _joinRequests.CanJoinAsync(userId.Value, request.LobbyCode))
            return BadRequest(new { Message = "Joining this room needs the host's approval." });

        try
        {
            var result = await _lobbyService.JoinLobbyAsync(userId.Value, request.LobbyCode);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }

    [HttpPost(ApiRoutes.Lobby.Leave)]
    public async Task<IActionResult> Leave([FromRoute] string code)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        await _lobbyService.LeaveLobbyAsync(userId.Value, code);
        return Ok();
    }

    [HttpPost(ApiRoutes.Lobby.Kick)]
    public async Task<IActionResult> Kick([FromRoute] string code, [FromBody] string targetUserId)
    {
        var requestUserId = GetUserId();
        if (requestUserId == null) return Unauthorized();

        try
        {
            var kickedId = await _lobbyService.KickPlayerAsync(requestUserId.Value, code, targetUserId);
            await _hub.Clients.User(kickedId.ToString()).SendAsync("ReceiveServerNotification", new ServerNotificationDto
            {
                Title = ServerNotificationTitle.KickedFromLobby,
                Body  = "You have been kicked from the lobby."
            });
            return Ok();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }

    [HttpPost(ApiRoutes.Lobby.Close)]
    public async Task<IActionResult> Close([FromRoute] string code)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        await _lobbyService.CloseLobbyAsync(userId.Value, code);
        return Ok();
    }

    [HttpPost(ApiRoutes.Lobby.Heartbeat)]
    public async Task<IActionResult> Heartbeat([FromRoute] string code)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        await _lobbyService.HeartbeatAsync(userId.Value, code);
        return Ok();
    }

    [HttpPut(ApiRoutes.Lobby.Map)]
    public async Task<IActionResult> SetMap([FromRoute] string code, [FromBody] SetMapRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        try
        {
            await _lobbyService.SetMapAsync(userId.Value, code, request.SelectedMap);
            return Ok();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }

    [HttpPost(ApiRoutes.Lobby.EndGame)]
    public async Task<IActionResult> EndGame([FromRoute] string code)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        try
        {
            await _lobbyService.EndGameAsync(userId.Value, code);
            return Ok();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }

    [HttpGet(ApiRoutes.Lobby.Get)]
    public async Task<IActionResult> Get([FromRoute] string code)
    {
        var result = await _lobbyService.GetLobbyAsync(code);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet(ApiRoutes.Lobby.Current)]
    public async Task<IActionResult> GetCurrent()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var result = await _lobbyService.GetCurrentLobbyByUserAsync(userId.Value);
        return result == null ? NotFound() : Ok(result);
    }
}
