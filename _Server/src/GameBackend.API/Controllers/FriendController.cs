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
    public async Task<IActionResult> GetFriends()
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

            var presence = await _tracker.GetPresence(friendUser.Id.ToString());
            
            string status = "Offline";
            string? currentRoomId = null;

            if (presence != null && presence.Status != UserStatus.Offline && activeLobbies.TryGetValue(friendUser.Id, out var lobbyCode))
            {
                status = "In Lobby";
                currentRoomId = lobbyCode;
            }
            else if (presence != null && presence.Status != UserStatus.Offline)
            {
                status = presence.Status == UserStatus.InLobby ? "In Lobby" : presence.Status.ToString();
                currentRoomId = presence.CurrentRoomId;
            }

            result.Add(new {
                UserId = friendUser.Id,
                FullName = friendUser.FullName ?? friendUser.Email.Split('@')[0],
                AvatarUrl = friendUser.AvatarUrl,
                Status = status,
                Relationship = "Friend",
                CurrentRoomId = currentRoomId
            });
        }
        
        var statusOrder = new Dictionary<string, int> {
            { "Playing", 0 }, { "In Lobby", 1 }, { "Online", 2 }, { "Offline", 3 }
        };
        var orderedResult = result.OrderBy(r => {
            var prop = r.GetType().GetProperty("Status")?.GetValue(r)?.ToString() ?? "Offline";
            return statusOrder.ContainsKey(prop) ? statusOrder[prop] : 4;
        }).ToList();

        return Ok(orderedResult);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string name)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var key = name?.ToLower() ?? "";
        var usersQuery = _context.Users.AsQueryable();
        
        var matches = await usersQuery
            .Where(u => u.Id != userId && ((u.FullName != null && u.FullName.ToLower().Contains(key)) || u.Id.ToString().ToLower().Contains(key)))
            .Take(50)
            .ToListAsync();

        var matchIds = matches.Select(u => u.Id).ToList();

        var friends = await _context.Friends
            .Where(f => f.UserId1 == userId || f.UserId2 == userId)
            .ToListAsync();
        
        var friendIds = friends.Select(f => f.UserId1 == userId ? f.UserId2 : f.UserId1).ToHashSet();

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
                status = "In Lobby";
                currentRoomId = lobbyCode;
            }
            else if (presence != null && presence.Status != UserStatus.Offline)
            {
                status = presence.Status == UserStatus.InLobby ? "In Lobby" : presence.Status.ToString();
                currentRoomId = presence.CurrentRoomId;
            }

            result.Add(new {
                UserId = u.Id,
                FullName = u.FullName ?? u.Email.Split('@')[0],
                AvatarUrl = u.AvatarUrl,
                Status = status,
                Relationship = friendIds.Contains(u.Id) ? "Friend" : "Stranger",
                CurrentRoomId = currentRoomId
            });
        }

        var statusOrder = new Dictionary<string, int> {
            { "Playing", 0 }, { "In Lobby", 1 }, { "Online", 2 }, { "Offline", 3 }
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
    public async Task<IActionResult> GetFriendRequests()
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
            var presence = await _tracker.GetPresence(r.SenderId.ToString());
            var status = presence?.Status ?? UserStatus.Offline;
            result.Add(new {
            RequestId = r.Id,
            UserId = r.SenderId,
            FullName = r.Sender.FullName ?? r.Sender.Email.Split('@')[0],
            AvatarUrl = r.Sender.AvatarUrl,
            Status = status == UserStatus.InLobby ? "In Lobby" : status.ToString(),
            RequestStatus = r.Status.ToString(),
            CreateAt = r.CreateAt
            });
        }

        return Ok(result);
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
            return Ok(new { Message = "Already friended." });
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
            return Ok(new { Message = "The other user has sent you a friend request. It has been automatically accepted and added to your friends list." });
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
                    AvatarUrl = sender.AvatarUrl,
                    Status = status == UserStatus.InLobby ? "In Lobby" : status.ToString(),
                    RequestStatus = myRequest.Status.ToString(),
                    CreateAt = myRequest.CreateAt
                });
            }
        }

        return Ok(new { Message = "Friend request sent successfully." });
    }

    [HttpPost("request/{requestId}/accept")]
    public async Task<IActionResult> AcceptFriendRequest(Guid requestId)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var request = await _context.FriendRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && r.ReceiverId == userId.Value);

        if (request == null) return NotFound("Friend request not found.");

        request.Status = FriendRequestStatus.Accepted;

        var u1 = request.SenderId.CompareTo(request.ReceiverId) < 0 ? request.SenderId : request.ReceiverId;
        var u2 = request.SenderId.CompareTo(request.ReceiverId) < 0 ? request.ReceiverId : request.SenderId;

        var existingFriend = await _context.Friends.AnyAsync(f => f.UserId1 == u1 && f.UserId2 == u2);
        if (!existingFriend)
        {
            _context.Friends.Add(new Friend { UserId1 = u1, UserId2 = u2 });
        }

        await _context.SaveChangesAsync();
        return Ok(new { Message = "Friend request accepted." });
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
        }

        return Ok(new { Message = "Friend removed successfully." });
    }
}

public class SendFriendRequestDto
{
    public Guid TargetUserId { get; set; }
}
