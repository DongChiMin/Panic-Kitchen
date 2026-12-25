using System;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Linq;
using GameBackend.Application.DTOs.Lobby;
using GameBackend.Application.Interfaces;
using GameBackend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.API.Hubs;

// Bắt buộc Client (Unity) phải gửi kèm JWT Token khi kết nối thì mới cho vào Hub này
[Authorize] 
public class PresenceHub : Hub
{
    private readonly IPresenceTracker _tracker;
    private readonly ILobbyService _lobbyService;
    private readonly ILobbyInviteService _lobbyInviteService;
    private readonly IJoinRequestService _joinRequestService;
    private readonly GameDbContext _db;

    // SignalR Hub cũng dùng Dependency Injection giống hệt Controller
    public PresenceHub(IPresenceTracker tracker, ILobbyService lobbyService, ILobbyInviteService lobbyInviteService,
        IJoinRequestService joinRequestService, GameDbContext db)
    {
        _tracker = tracker;
        _lobbyService = lobbyService;
        _lobbyInviteService = lobbyInviteService;
        _joinRequestService = joinRequestService;
        _db = db;
    }

    // Hàm này TỰ ĐỘNG CHẠY khi Unity gọi lệnh Connect thành công
    public override async Task OnConnectedAsync()
    {
        // 1. Trích xuất UserId từ Token mà Unity gửi lên
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (userId != null)
        {
            var session = Context.User?.FindFirst("login_session")?.Value;
            if (!Guid.TryParse(userId, out var connectedUserId) || !Guid.TryParse(session, out var sessionId) ||
                !await _db.Users.AsNoTracking().AnyAsync(u => u.Id == connectedUserId && u.CurrentLoginSessionId == sessionId))
            {
                Context.Abort();
                return;
            }
            // 2. Lưu vào Tracker (bộ nhớ RAM)
            // Context.ConnectionId là 1 chuỗi string ngẫu nhiên duy nhất cho mỗi thiết bị
            bool isNewOnline = await _tracker.UserConnected(userId, Context.ConnectionId);

            // 3. Nếu user thực sự chuyển từ Offline -> Online (chứ không phải mở thêm tab)
            if (isNewOnline)
            {
                // Broadcast (Gửi tín hiệu) tới TẤT CẢ các client khác đang kết nối
                // để họ cập nhật UI (chữ xanh lá cây)
                await Clients.Others.SendAsync("UserIsOnline", userId);
            }
        }

        await base.OnConnectedAsync();
    }

    // Hàm này TỰ ĐỘNG CHẠY khi Unity đóng game, tắt mạng, hoặc gọi lệnh Disconnect
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var rawSession = Context.User?.FindFirst("login_session")?.Value;
        if (!Guid.TryParse(userId, out var disconnectedUserId) ||
            !Guid.TryParse(rawSession, out var disconnectedSessionId) ||
            !await _db.Users.AsNoTracking().AnyAsync(u => u.Id == disconnectedUserId && u.CurrentLoginSessionId == disconnectedSessionId))
        {
            await base.OnDisconnectedAsync(exception);
            return;
        }
        if (userId != null)
        {
            bool isOffline = await _tracker.UserDisconnected(userId, Context.ConnectionId);
            if (isOffline)
            {
                await Clients.Others.SendAsync("UserIsOffline", userId);
                if (Guid.TryParse(userId, out var id))
                {
                    // Đang xin vào phòng mà offline: báo host gỡ thẻ yêu cầu để không đồng ý một người đã thoát.
                    foreach (var request in await _joinRequestService.CancelAllAsync(id))
                        await Clients.User(request.HostId.ToString()).SendAsync("JoinRequestCancelled", new { RequestId = request.RequestId.ToString() });

                    var lobby = await _lobbyService.GetCurrentLobbyByUserAsync(id);
                    if (lobby != null)
                        await _lobbyService.LeaveLobbyAsync(id, lobby.LobbyCode);
                }
            }
        }
        await base.OnDisconnectedAsync(exception);

    }
    public async Task UpdateStatus(UserStatus newStatus, string? roomId = null)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null) return;

        if (newStatus == UserStatus.Online)
        {
            roomId = null;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(roomId) || !Guid.TryParse(userId, out var parsedUserId))
                throw new HubException("A valid lobby is required for this presence status.");
            var lobby = await _lobbyService.GetLobbyAsync(roomId);
            var expectedStatus = newStatus == UserStatus.InLobby ? "Pending" : "Playing";
            if (lobby == null || lobby.Status != expectedStatus || lobby.Members.All(member => member.UserId != parsedUserId))
                throw new HubException("You are not in a lobby with that status.");
        }

        await _tracker.SetStatus(userId, newStatus);

        if (!string.IsNullOrEmpty(roomId))
        {
            await _tracker.SetRoom(userId, roomId);
        }
        else if (newStatus == GameBackend.Domain.Enums.UserStatus.Online)
        {
            await _tracker.ClearRoom(userId);
        }
        await Clients.Others.SendAsync("UserStatusChanged", userId, (int)newStatus);
    }

    public async Task<LobbyInviteDto> InvitePlayer(Guid targetUserId, string lobbyCode)
    {
        var senderId = GetUserId();
        if (senderId == null) throw new HubException("Invalid user identity.");
        try
        {
            var invite = await _lobbyInviteService.CreateAsync(senderId.Value, targetUserId, lobbyCode);
            await Clients.User(targetUserId.ToString()).SendAsync("ReceiveLobbyInvite", invite);
            return invite;
        }
        catch (InvalidOperationException ex)
        {
            throw new HubException(ex.Message); // để client hiện đúng lý do (offline, phòng đầy, ...)
        }
    }

    public Task<IReadOnlyList<LobbyInviteDto>> GetPendingLobbyInvites()
    {
        var userId = GetUserId();
        if (userId == null) throw new HubException("Invalid user identity.");
        return _lobbyInviteService.GetPendingAsync(userId.Value);
    }

    public async Task DismissLobbyInvite(string inviteId)
    {
        var userId = GetUserId();
        if (userId == null || !Guid.TryParse(inviteId, out var id)) throw new HubException("Invalid invite.");
        await _lobbyInviteService.DismissAsync(userId.Value, id);
    }

    public async Task RejectLobbyInvite(string inviteId)
    {
        var userId = GetUserId();
        if (userId == null || !Guid.TryParse(inviteId, out var id)) throw new HubException("Invalid invite.");
        var senderId = await _lobbyInviteService.RejectAsync(userId.Value, id);
        if (senderId.HasValue)
        {
            await Clients.User(senderId.Value.ToString()).SendAsync("ReceiveServerNotification", new ServerNotificationDto
            {
                Title = ServerNotificationTitle.DecliningInvitation,
                Body = "Your lobby invitation was declined."
            });
        }
    }

    // Người chơi xin vào phòng: chuyển tới host để xác nhận (không vào thẳng được).
    public async Task<LobbyInviteDto> RequestJoinLobby(string lobbyCode)
    {
        var userId = GetUserId();
        if (userId == null) throw new HubException("Invalid user identity.");
        try
        {
            var created = await _joinRequestService.CreateAsync(userId.Value, lobbyCode);
            await Clients.User(created.HostId.ToString()).SendAsync("ReceiveJoinRequest", created.Dto);
            return created.Dto;
        }
        catch (InvalidOperationException ex)
        {
            throw new HubException(ex.Message);
        }
    }

    public async Task RespondJoinRequest(string requestId, bool accept)
    {
        var hostId = GetUserId();
        if (hostId == null || !Guid.TryParse(requestId, out var id)) throw new HubException("Invalid request.");
        try
        {
            var decision = await _joinRequestService.RespondAsync(hostId.Value, id, accept);
            await Clients.User(decision.RequesterId.ToString()).SendAsync("JoinRequestResolved", new JoinRequestResultDto
            {
                RequestId = requestId,
                Accepted = decision.Accepted,
                LobbyCode = decision.LobbyCode,
                Message = decision.Accepted ? "The host accepted your request." : "The host declined your request."
            });
        }
        catch (InvalidOperationException ex)
        {
            throw new HubException(ex.Message);
        }
    }

    public async Task CancelJoinRequest(string requestId)
    {
        var userId = GetUserId();
        if (userId == null || !Guid.TryParse(requestId, out var id)) return;
        var hostId = await _joinRequestService.CancelAsync(userId.Value, id);
        // Host cần gỡ thẻ yêu cầu, tránh bấm Accept vào yêu cầu đã hủy.
        if (hostId.HasValue)
            await Clients.User(hostId.Value.ToString()).SendAsync("JoinRequestCancelled", new { RequestId = requestId });
    }

    public async Task SetLobbyReady(string lobbyCode, bool isReady)
    {
        var userId = GetUserId();
        if (userId == null) throw new HubException("Invalid user identity.");
        await _lobbyService.SetReadyAsync(userId.Value, lobbyCode, isReady);
    }

    public async Task StartLobbyGame(string lobbyCode)
    {
        var userId = GetUserId();
        if (userId == null) throw new HubException("Invalid user identity.");
        await _lobbyService.StartGameAsync(userId.Value, lobbyCode);
        var lobby = await _lobbyService.GetLobbyAsync(lobbyCode);
        if (lobby != null)
        {
            foreach (var member in lobby.Members)
            {
                await _tracker.SetStatus(member.UserId.ToString(), UserStatus.InGame);
                await _tracker.SetRoom(member.UserId.ToString(), lobbyCode);
                await Clients.Others.SendAsync("UserStatusChanged", member.UserId.ToString(), (int)UserStatus.InGame);
            }
            await Clients.Users(lobby.Members.Select(member => member.UserId.ToString()))
                .SendAsync("LobbyGameStarted", lobbyCode);
        }
    }

    private Guid? GetUserId()
    {
        var raw = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(raw, out var userId) ? userId : null;
    }
}
