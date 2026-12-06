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
    private readonly IPresenceTracker _tracker;

    public LobbyController(ILobbyService lobbyService, IHubContext<PresenceHub> hub, IJoinRequestService joinRequests, GameDbContext db,
        IPresenceTracker tracker)
    {
        _lobbyService = lobbyService;
        _hub = hub;
        _joinRequests = joinRequests;
        _db = db;
        _tracker = tracker;
    }

    private Task<List<Guid>> GetMemberIdsAsync(string code) =>
        _db.LobbyMembers.AsNoTracking().Where(m => m.LobbyId == code).Select(m => m.UserId).ToListAsync();

    /// <summary>
    /// Đồng bộ presence theo lobby thật trong DB sau mỗi thao tác REST (tạo/vào/rời/kick/đóng/kết thúc ván),
    /// để bạn bè không bị kẹt "InLobby/InGame" khi client không kịp (hoặc không thể) tự báo trạng thái.
    /// </summary>
    private async Task SyncPresenceAsync(IEnumerable<Guid> userIds)
    {
        foreach (var id in userIds.Distinct())
        {
            var key = id.ToString();
            var presence = await _tracker.GetPresence(key);
            if (presence == null || presence.Status == GameBackend.Domain.Enums.UserStatus.Offline) continue;
            var oldStatus = presence.Status; // presence là tham chiếu sống, đọc trước khi SetStatus

            var membership = await _db.LobbyMembers.AsNoTracking()
                .Where(m => m.UserId == id)
                .Select(m => new { m.LobbyId, m.Lobby.Status })
                .FirstOrDefaultAsync();

            var status = membership == null ? GameBackend.Domain.Enums.UserStatus.Online
                : membership.Status == GameBackend.Domain.Enums.LobbyStatus.Playing ? GameBackend.Domain.Enums.UserStatus.InGame
                : membership.Status == GameBackend.Domain.Enums.LobbyStatus.Pending ? GameBackend.Domain.Enums.UserStatus.InLobby
                : GameBackend.Domain.Enums.UserStatus.Online;

            if (status == GameBackend.Domain.Enums.UserStatus.Online)
            {
                await _tracker.SetStatus(key, status);
                await _tracker.ClearRoom(key);
            }
            else
            {
                await _tracker.SetStatus(key, status);
                await _tracker.SetRoom(key, membership!.LobbyId);
            }
            if (oldStatus != status || status == GameBackend.Domain.Enums.UserStatus.Online)
                await _hub.Clients.All.SendAsync("UserStatusChanged", key, (int)status);
        }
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
            await SyncPresenceAsync(new[] { userId.Value });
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
            await SyncPresenceAsync(new[] { userId.Value });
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

        var affected = await GetMemberIdsAsync(code); // host rời = đóng phòng => cả phòng đổi trạng thái
        await _lobbyService.LeaveLobbyAsync(userId.Value, code);
        await SyncPresenceAsync(affected.Append(userId.Value));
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
            await SyncPresenceAsync(new[] { kickedId });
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

        var affected = await GetMemberIdsAsync(code);
        await _lobbyService.CloseLobbyAsync(userId.Value, code);
        await SyncPresenceAsync(affected);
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
            await SyncPresenceAsync(await GetMemberIdsAsync(code)); // Playing -> Pending: cả phòng quay lại InLobby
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
