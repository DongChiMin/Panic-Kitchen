using GameBackend.API.Constants;
using GameBackend.API.Hubs;
using GameBackend.Application.DTOs.Lobby;
using GameBackend.Application.Interfaces;
using GameBackend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.Linq;
using System.Security.Claims;

namespace GameBackend.API.Controllers;

[ApiController]
[Route(ApiRoutes.Lobby.Controller)]
[Authorize]
public class LobbyController : ControllerBase
{
    private static readonly ConcurrentDictionary<Guid, List<LobbyInviteDto>> _pendingInvites = new();

    private readonly ILobbyService _lobbyService;
    private readonly GameDbContext _context;
    private readonly IHubContext<PresenceHub>? _hubContext;
    private readonly IPresenceTracker _presenceTracker;

    public LobbyController(ILobbyService lobbyService, GameDbContext context, IPresenceTracker presenceTracker, IHubContext<PresenceHub>? hubContext = null)
    {
        _lobbyService = lobbyService;
        _context = context;
        _presenceTracker = presenceTracker;
        _hubContext = hubContext;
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

        try
        {
            var result = await _lobbyService.JoinLobbyAsync(userId.Value, request.LobbyCode);
            if (_pendingInvites.TryGetValue(userId.Value, out var userInvites))
            {
                lock (userInvites)
                {
                    userInvites.RemoveAll(x => x.LobbyCode == request.LobbyCode);
                }
            }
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

    [HttpPost(ApiRoutes.Lobby.Start)]
    public async Task<IActionResult> Start([FromRoute] string code)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        try
        {
            await _lobbyService.StartGameAsync(userId.Value, code);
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

    [HttpPost(ApiRoutes.Lobby.Invite)]
    public async Task<IActionResult> Invite([FromBody] InvitePlayerRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        if (userId == request.TargetUserId)
            return BadRequest(new { Message = "Cannot invite yourself." });

        var lobby = await _lobbyService.GetLobbyAsync(request.LobbyCode);
        if (lobby == null)
            return NotFound(new { Message = "Lobby not found." });

        if (lobby.Status != "Pending")
            return BadRequest(new { Message = "Lobby is no longer pending." });

        if (lobby.Members.Count >= lobby.MaxPlayers)
            return BadRequest(new { Message = "Lobby is full." });

        var sender = await _context.Users.FindAsync(userId.Value);
        var senderName = sender?.FullName ?? sender?.Email.Split('@')[0] ?? "Player";

        var inviteDto = new LobbyInviteDto
        {
            InviteId = Guid.NewGuid().ToString(),
            SenderId = userId.Value,
            SenderName = senderName,
            LobbyCode = lobby.LobbyCode,
            StatusLobby = lobby.Status,
            CurrentMembers = lobby.Members.Count,
            MaxMembers = lobby.MaxPlayers,
            CreatedAt = DateTime.UtcNow
        };

        // Lưu vào danh sách chờ trong bộ nhớ cho TargetUserId
        var targetPresence = await _presenceTracker.GetPresence(request.TargetUserId.ToString());
        if (targetPresence == null || targetPresence.Status == GameBackend.Domain.Enums.UserStatus.Offline)
            return BadRequest(new { Message = "The invited player is offline." });

        if (_hubContext != null)
        {
            await _hubContext.Clients.User(request.TargetUserId.ToString()).SendAsync("ReceiveLobbyInvite", inviteDto);
        }

        return Ok(inviteDto);
    }

    [HttpGet(ApiRoutes.Lobby.Invites)]
    public async Task<IActionResult> GetPendingInvites()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        if (!_pendingInvites.TryGetValue(userId.Value, out var list))
        {
            return Ok(new List<LobbyInviteDto>());
        }

        List<LobbyInviteDto> validInvites;
        lock (list)
        {
            // Tự dọn các lời mời đã quá hạn 5 phút
            list.RemoveAll(x => (DateTime.UtcNow - x.CreatedAt).TotalMinutes > 5);
            validInvites = list.ToList();
        }

        var result = new List<LobbyInviteDto>();
        foreach (var inv in validInvites)
        {
            var lobby = await _lobbyService.GetLobbyAsync(inv.LobbyCode);
            if (lobby != null && lobby.Status == "Pending" && lobby.Members.Count < lobby.MaxPlayers)
            {
                inv.StatusLobby = lobby.Status;
                inv.CurrentMembers = lobby.Members.Count;
                inv.MaxMembers = lobby.MaxPlayers;
                result.Add(inv);
            }
            else
            {
                lock (list)
                {
                    list.RemoveAll(x => x.InviteId == inv.InviteId);
                }
            }
        }

        return Ok(result);
    }

    [HttpDelete("invites/{inviteId}")]
    public IActionResult DismissInvite([FromRoute] string inviteId)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        if (_pendingInvites.TryGetValue(userId.Value, out var list))
        {
            lock (list)
            {
                list.RemoveAll(x => x.InviteId == inviteId);
            }
        }
        return Ok();
    }

    [HttpPost("invites/{inviteId}/reject")]
    public async Task<IActionResult> RejectInvite([FromRoute] string inviteId, [FromBody] RejectLobbyInviteRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();
        if (request.SenderId == Guid.Empty || request.SenderId == userId.Value) return BadRequest();

        if (_hubContext != null)
        {
            await _hubContext.Clients.User(request.SenderId.ToString()).SendAsync("ReceiveServerNotification", new ServerNotificationDto
            {
                Title = ServerNotificationTitle.DecliningInvitation,
                Body = "Your lobby invitation was declined."
            });
        }

        return Ok();
    }
}

