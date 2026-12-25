using GameBackend.API.Constants;
using GameBackend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using GameBackend.Domain.Enums;
using GameBackend.Domain.Entities;
using Microsoft.AspNetCore.SignalR;
using GameBackend.API.Hubs;
using GameBackend.Application.Interfaces;
using System.Globalization;
using System.Text;

namespace GameBackend.API.Controllers;

[ApiController]
[Route(ApiRoutes.Friend.Controller)]
[Authorize]
public class FriendController : ControllerBase
{
    private readonly GameDbContext _context;
    private readonly IHubContext<PresenceHub>? _hubContext;
    private readonly IPresenceTracker _tracker;

    public FriendController(GameDbContext context, IPresenceTracker tracker, IHubContext<PresenceHub>? hubContext = null)
    {
        _context = context;
        _tracker = tracker;
        _hubContext = hubContext;
    }

    private Guid? GetUserId()
    {
        var idString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idString, out var id) ? id : null;
    }

    [HttpGet]
    public async Task<IActionResult> GetFriends([FromQuery] string? name = null)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var friends = await _context.Friends
            .Include(f => f.User1)
            .Include(f => f.User2)
            .Where(f => f.UserId1 == userId || f.UserId2 == userId)
            .ToListAsync();

        var friendUserIds = friends.Select(f => f.UserId1 == userId ? f.UserId2 : f.UserId1).Distinct().ToList();

        var activeLobbies = await _context.LobbyMembers
            .Include(m => m.Lobby)
            .Where(m => friendUserIds.Contains(m.UserId) && m.Lobby.Status == LobbyStatus.Pending)
            .ToDictionaryAsync(m => m.UserId, m => m.LobbyId);


        var result = new List<object>();
        var seenUserIds = new HashSet<Guid>();
        foreach (var f in friends)
        {
            var friendUser = f.UserId1 == userId ? f.User2 : f.User1;
            if (friendUser == null || !seenUserIds.Add(friendUser.Id)) continue;
            var displayName = friendUser.FullName ?? friendUser.Email.Split('@')[0];
            if (!Matches(displayName, name)) continue;

            var presence = await _tracker.GetPresence(friendUser.Id.ToString());
            
            string status = "Offline";
            string? currentRoomId = null;

            if (presence != null && presence.Status != UserStatus.Offline && activeLobbies.TryGetValue(friendUser.Id, out var lobbyCode))
            {
                status = "InLobby";
                currentRoomId = lobbyCode;
            }
            else if (presence != null && presence.Status != UserStatus.Offline)
            {
                status = presence.Status == UserStatus.InLobby ? "InLobby" : presence.Status.ToString();
                currentRoomId = presence.CurrentRoomId;
            }

            result.Add(new {
                UserId = friendUser.Id,
                FullName = displayName,
                AvatarUrl = friendUser.AvatarUrl ?? string.Empty,
                Status = status,
                Relationship = "Friend",
                CurrentRoomId = currentRoomId
            });
        }
        
        var statusOrder = new Dictionary<string, int> {
            { "InGame", 0 }, { "InLobby", 1 }, { "Online", 2 }, { "Offline", 3 }
        };
        var orderedResult = result.OrderBy(r => {
            var prop = r.GetType().GetProperty("Status")?.GetValue(r)?.ToString() ?? "Offline";
            return statusOrder.ContainsKey(prop) ? statusOrder[prop] : 4;
        }).ToList();

        return Ok(orderedResult);
    }

    private const int MaxSearchResults = 50;
    private const int MaxKeywordLength = 50;

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? name = null, [FromQuery] bool excludeFriends = false)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var friends = await _context.Friends
            .Where(f => f.UserId1 == userId || f.UserId2 == userId)
            .ToListAsync();
        var friendIds = friends.Select(f => f.UserId1 == userId ? f.UserId2 : f.UserId1).ToHashSet();

        // Lọc và giới hạn ngay trong DB (tối đa MaxSearchResults dòng), không tải toàn bộ bảng Users.
        var usersQuery = _context.Users.AsNoTracking().Where(u => u.Id != userId && u.IsActive);
        if (excludeFriends)
        {
            var friendIdList = friendIds.ToList();
            usersQuery = usersQuery.Where(u => !friendIdList.Contains(u.Id));
        }

        var keyword = name?.Trim();
        if (keyword is { Length: > MaxKeywordLength }) keyword = keyword[..MaxKeywordLength];
        if (!string.IsNullOrEmpty(keyword))
        {
            // Không phân biệt hoa/thường lẫn dấu (extension unaccent): "an" khớp "Ân", "dung" khớp "Dũng".
            var escaped = keyword.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            var contains = $"%{escaped}%";
            var prefix = $"{escaped}%";
            // Chỉ khớp theo Id khi người dùng dán gần đủ mã (hex/gạch ngang, >= 8 ký tự), tránh "a" khớp bừa mọi Id.
            bool searchById = keyword.Length >= 8 && keyword.All(c => Uri.IsHexDigit(c) || c == '-');

            usersQuery = usersQuery.Where(u =>
                EF.Functions.ILike(EF.Functions.Unaccent(u.FullName ?? u.Email), EF.Functions.Unaccent(contains)) ||
                (searchById && EF.Functions.ILike(u.Id.ToString(), contains)));

            // Tên bắt đầu bằng từ khóa lên trước, rồi mới tới tên chứa từ khóa.
            usersQuery = usersQuery
                .OrderBy(u => EF.Functions.ILike(EF.Functions.Unaccent(u.FullName ?? u.Email), EF.Functions.Unaccent(prefix)) ? 0 : 1)
                .ThenBy(u => u.FullName ?? u.Email);
        }
        else
        {
            usersQuery = usersQuery.OrderBy(u => u.FullName ?? u.Email);
        }

        var matches = await usersQuery
            .Take(MaxSearchResults)
            .Select(u => new { u.Id, u.FullName, u.Email, u.AvatarUrl })
            .ToListAsync();

        var matchIds = matches.Select(u => u.Id).ToList();

        var sentRequestIds = (await _context.FriendRequests
            .Where(r => r.SenderId == userId.Value && r.Status == FriendRequestStatus.Pending)
            .Select(r => r.ReceiverId)
            .ToListAsync()).ToHashSet();

        var activeLobbies = await _context.LobbyMembers
            .Include(m => m.Lobby)
            .Where(m => matchIds.Contains(m.UserId) && m.Lobby.Status == LobbyStatus.Pending)
            .ToDictionaryAsync(m => m.UserId, m => m.LobbyId);


        var result = new List<object>();
        foreach (var u in matches)
        {
            var presence = await _tracker.GetPresence(u.Id.ToString());
            string status = "Offline";
            string? currentRoomId = null;

            if (presence != null && presence.Status != UserStatus.Offline && activeLobbies.TryGetValue(u.Id, out var lobbyCode))
            {
                status = "InLobby";
                currentRoomId = lobbyCode;
            }
            else if (presence != null && presence.Status != UserStatus.Offline)
            {
                status = presence.Status == UserStatus.InLobby ? "InLobby" : presence.Status.ToString();
                currentRoomId = presence.CurrentRoomId;
            }

            result.Add(new {
                UserId = u.Id,
                FullName = u.FullName ?? u.Email.Split('@')[0],
                AvatarUrl = u.AvatarUrl ?? string.Empty,
                Status = status,
                Relationship = friendIds.Contains(u.Id) ? "Friend" : sentRequestIds.Contains(u.Id) ? "RequestSent" : "Stranger",
                CurrentRoomId = currentRoomId
            });
        }

        var statusOrder = new Dictionary<string, int> {
        { "InGame", 0 }, { "InLobby", 1 }, { "Online", 2 }, { "Offline", 3 }
        };

        var orderedResult = result
            .OrderBy(r => (string)(r.GetType().GetProperty("Relationship")?.GetValue(r) ?? "") == "Friend" ? 0 : 1)
            .ThenBy(r => {
                var prop = r.GetType().GetProperty("Status")?.GetValue(r)?.ToString() ?? "Offline";
                return statusOrder.ContainsKey(prop) ? statusOrder[prop] : 4;
            })
            .ToList();

        return Ok(orderedResult);
    }

    [HttpGet("request")]
    public async Task<IActionResult> GetFriendRequests([FromQuery] string? name = null)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var requests = await _context.FriendRequests
            .Include(r => r.Sender)
            .Where(r => r.ReceiverId == userId.Value)
            .OrderByDescending(r => r.CreateAt)
            .ToListAsync();

        var result = new List<object>();
        foreach (var r in requests)
        {
            var displayName = r.Sender.FullName ?? r.Sender.Email.Split('@')[0];
            if (!Matches(displayName, name)) continue;
            var presence = await _tracker.GetPresence(r.SenderId.ToString());
            var status = presence?.Status ?? UserStatus.Offline;
            result.Add(new {
            RequestId = r.Id,
            UserId = r.SenderId,
            FullName = displayName,
            AvatarUrl = r.Sender.AvatarUrl ?? string.Empty,
            Status = status == UserStatus.InLobby ? "InLobby" : status.ToString(),
            RequestStatus = r.Status.ToString(),
            CreateAt = r.CreateAt
            });
        }

        return Ok(result);
    }

    private static bool Matches(string value, string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        return Fold(value).Contains(Fold(query.Trim()), StringComparison.Ordinal);
    }

    private static string Fold(string value)
    {
        var builder = new StringBuilder();
        foreach (char ch in value.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            builder.Append(ch == 'đ' ? 'd' : ch);
        }
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    [HttpPost("request")]
    public async Task<IActionResult> SendFriendRequest([FromBody] SendFriendRequestDto dto)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();
        if (userId == dto.TargetUserId) return BadRequest("Cannot add yourself.");

        var u1 = userId.Value.CompareTo(dto.TargetUserId) < 0 ? userId.Value : dto.TargetUserId;
        var u2 = userId.Value.CompareTo(dto.TargetUserId) < 0 ? dto.TargetUserId : userId.Value;

        var isAlreadyFriend = await _context.Friends.AnyAsync(f => f.UserId1 == u1 && f.UserId2 == u2);
        if (isAlreadyFriend)
        {
            return Ok(new { Message = "Already friended.", Accepted = true });
        }

        var myRequest = await _context.FriendRequests
            .FirstOrDefaultAsync(r => r.SenderId == userId.Value && r.ReceiverId == dto.TargetUserId);

        if (myRequest == null)
        {
            myRequest = new FriendRequest
            {
                SenderId = userId.Value,
                ReceiverId = dto.TargetUserId,
                Status = FriendRequestStatus.Pending,
                CreateAt = DateTime.UtcNow
            };
            _context.FriendRequests.Add(myRequest);
        }
        else if (myRequest.Status != FriendRequestStatus.Pending)
        {
            myRequest.Status = FriendRequestStatus.Pending;
            myRequest.CreateAt = DateTime.UtcNow;
        }

        var reverseRequest = await _context.FriendRequests
            .FirstOrDefaultAsync(r => r.SenderId == dto.TargetUserId && r.ReceiverId == userId.Value && r.Status == FriendRequestStatus.Pending);

        if (reverseRequest != null)
        {
            myRequest.Status = FriendRequestStatus.Accepted;
            reverseRequest.Status = FriendRequestStatus.Accepted;

            if (!await _context.Friends.AnyAsync(f => f.UserId1 == u1 && f.UserId2 == u2))
            {
                _context.Friends.Add(new Friend { UserId1 = u1, UserId2 = u2 });
            }

            await _context.SaveChangesAsync();
            // Người kia đã gửi lời mời trước: lời mời của họ vừa được chấp nhận.
            await NotifyFriendRequestAcceptedAsync(dto.TargetUserId, userId.Value);
            return Ok(new { Message = "The other user has sent you a friend request. It has been automatically accepted and added to your friends list.", Accepted = true });
        }

        await _context.SaveChangesAsync();

        if (_hubContext != null)
        {
            var sender = await _context.Users.FindAsync(userId.Value);
            if (sender != null)
            {
                var presence = await _tracker.GetPresence(sender.Id.ToString());
                var status = presence?.Status ?? UserStatus.Offline;
                await _hubContext.Clients.User(dto.TargetUserId.ToString()).SendAsync("ReceiveFriendRequest", new
                {
                    RequestId = myRequest.Id,
                    UserId = userId.Value,
                    FullName = sender.FullName ?? sender.Email.Split('@')[0],
                    AvatarUrl = sender.AvatarUrl ?? string.Empty,
                    Status = status == UserStatus.InLobby ? "InLobby" : status.ToString(),
                    RequestStatus = myRequest.Status.ToString(),
                    CreateAt = myRequest.CreateAt
                });
            }
        }

        return Ok(new { Message = "Friend request sent successfully.", Accepted = false });
    }

    /// <summary>Hủy lời mời kết bạn đang chờ mà người dùng hiện tại đã gửi tới targetUserId.</summary>
    [HttpDelete("request/{targetUserId}")]
    public async Task<IActionResult> CancelFriendRequest(Guid targetUserId)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var request = await _context.FriendRequests
            .FirstOrDefaultAsync(r => r.SenderId == userId.Value && r.ReceiverId == targetUserId &&
                                      r.Status == FriendRequestStatus.Pending);
        if (request != null)
        {
            var requestId = request.Id;
            _context.FriendRequests.Remove(request);
            await _context.SaveChangesAsync();
            // Người nhận cần gỡ lời mời khỏi danh sách (nếu không, bấm Accept sẽ 404).
            await NotifyAsync(targetUserId, "FriendRequestCancelled", new { UserId = userId.Value, RequestId = requestId });
        }

        return Ok(new { Message = "Friend request cancelled." });
    }

    [HttpPost("request/{requestId}/accept")]
    public async Task<IActionResult> AcceptFriendRequest(Guid requestId)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var request = await _context.FriendRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && r.ReceiverId == userId.Value);

        if (request == null) return NotFound("Friend request not found.");
        if (request.Status == FriendRequestStatus.Rejected) return Conflict("Friend request was already rejected.");

        request.Status = FriendRequestStatus.Accepted;

        var u1 = request.SenderId.CompareTo(request.ReceiverId) < 0 ? request.SenderId : request.ReceiverId;
        var u2 = request.SenderId.CompareTo(request.ReceiverId) < 0 ? request.ReceiverId : request.SenderId;

        var existingFriend = await _context.Friends.AnyAsync(f => f.UserId1 == u1 && f.UserId2 == u2);
        if (!existingFriend)
        {
            _context.Friends.Add(new Friend { UserId1 = u1, UserId2 = u2 });
        }

        await _context.SaveChangesAsync();
        await NotifyFriendRequestAcceptedAsync(request.SenderId, userId.Value);
        return Ok(new { Message = "Friend request accepted." });
    }

    /// <summary>Báo realtime cho người đã gửi lời mời (notifyUserId) rằng accepterId đã đồng ý kết bạn.</summary>
    private async Task NotifyFriendRequestAcceptedAsync(Guid notifyUserId, Guid accepterId)
    {
        if (_hubContext == null) return;
        var accepter = await _context.Users.FindAsync(accepterId);
        if (accepter == null) return;
        var presence = await _tracker.GetPresence(accepter.Id.ToString());
        var status = presence?.Status ?? UserStatus.Offline;
        await _hubContext.Clients.User(notifyUserId.ToString()).SendAsync("FriendRequestAccepted", new
        {
            UserId = accepter.Id,
            FullName = accepter.FullName ?? accepter.Email.Split('@')[0],
            AvatarUrl = accepter.AvatarUrl ?? string.Empty,
            Status = status == UserStatus.InLobby ? "InLobby" : status.ToString(),
            Relationship = "Friend"
        });
    }

    [HttpPost("request/{requestId}/reject")]
    public async Task<IActionResult> RejectFriendRequest(Guid requestId)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var request = await _context.FriendRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && r.ReceiverId == userId.Value);

        if (request == null) return NotFound("Friend request not found.");

        request.Status = FriendRequestStatus.Rejected;
        await _context.SaveChangesAsync();
        // Báo (không toast) cho người gửi để bỏ trạng thái Pending, quay lại nút "+".
        await NotifyAsync(request.SenderId, "FriendRequestRejected", new { UserId = userId.Value, RequestId = request.Id });

        return Ok(new { Message = "Friend request rejected." });
    }

    [HttpDelete("{targetUserId}")]
    public async Task<IActionResult> RemoveFriend(Guid targetUserId)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var u1 = userId.Value.CompareTo(targetUserId) < 0 ? userId.Value : targetUserId;
        var u2 = userId.Value.CompareTo(targetUserId) < 0 ? targetUserId : userId.Value;

        var existing = await _context.Friends.FirstOrDefaultAsync(f => f.UserId1 == u1 && f.UserId2 == u2);
        if (existing != null)
        {
            _context.Friends.Remove(existing);
            await _context.SaveChangesAsync();
            await NotifyAsync(targetUserId, "FriendRemoved", new { UserId = userId.Value });
        }

        return Ok(new { Message = "Friend removed successfully." });
    }

    private async Task NotifyAsync(Guid userId, string method, object payload)
    {
        if (_hubContext == null) return;
        await _hubContext.Clients.User(userId.ToString()).SendAsync(method, payload);
    }
}

public class SendFriendRequestDto
{
    public Guid TargetUserId { get; set; }
}
