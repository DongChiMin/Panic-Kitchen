using System.Collections.Concurrent;
using GameBackend.Application.DTOs.Lobby;
using GameBackend.Application.Interfaces;
using GameBackend.Domain.Enums;
using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Infrastructure.Services;

public sealed class JoinRequestService : IJoinRequestService
{
    private const int MaxMembers = 4;
    private static readonly TimeSpan RequestLifetime = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan ApprovalLifetime = TimeSpan.FromSeconds(30);

    private sealed record Entry(Guid Id, Guid RequesterId, Guid HostId, string LobbyCode, DateTime CreatedAt, DateTime ExpiresAt);

    // Dữ liệu tạm trong RAM (hết hạn sau vài chục giây), dùng chung giữa các scope.
    private static readonly ConcurrentDictionary<Guid, Entry> Requests = new();
    private static readonly ConcurrentDictionary<(Guid UserId, string LobbyCode), DateTime> Approvals = new();

    private readonly GameDbContext _db;
    private readonly IPresenceTracker _presence;

    public JoinRequestService(GameDbContext db, IPresenceTracker presence)
    {
        _db = db;
        _presence = presence;
    }

    public async Task<JoinRequestCreated> CreateAsync(Guid requesterId, string lobbyCode)
    {
        Prune();
        var lobby = await _db.Lobbies.Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == lobbyCode && x.Status == LobbyStatus.Pending);
        if (lobby == null)
            throw new InvalidOperationException("That room doesn't exist or isn't open.");
        if (lobby.Members.Any(x => x.UserId == requesterId))
            throw new InvalidOperationException("You are already in that room.");
        if (lobby.Members.Count >= MaxMembers)
            throw new InvalidOperationException("That room is full.");

        var hostPresence = await _presence.GetPresence(lobby.HostUserId.ToString());
        if (hostPresence == null || hostPresence.Status == UserStatus.Offline)
            throw new InvalidOperationException("The host of that room is offline.");

        var requester = await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == requesterId && x.IsActive)
            ?? throw new InvalidOperationException("Player was not found.");

        var now = DateTime.UtcNow;
        var existing = Requests.Values.FirstOrDefault(r => r.RequesterId == requesterId && r.LobbyCode == lobbyCode && r.ExpiresAt > now);
        var entry = existing ?? new Entry(Guid.NewGuid(), requesterId, lobby.HostUserId, lobbyCode, now, now.Add(RequestLifetime));
        Requests[entry.Id] = entry;

        var dto = new LobbyInviteDto
        {
            InviteId = entry.Id.ToString(),
            SenderId = requesterId,
            SenderName = requester.FullName ?? requester.Email.Split('@')[0],
            SenderAvatarUrl = requester.AvatarUrl ?? string.Empty,
            LobbyCode = lobbyCode,
            StatusLobby = lobby.Status.ToString(),
            CurrentMembers = lobby.Members.Count,
            MaxMembers = MaxMembers,
            CreatedAt = entry.CreatedAt,
            IsJoinRequest = true,
            LifetimeSeconds = (int)RequestLifetime.TotalSeconds
        };
        return new JoinRequestCreated(dto, lobby.HostUserId);
    }

    public async Task<JoinRequestDecision> RespondAsync(Guid hostId, Guid requestId, bool accept)
    {
        if (!Requests.TryGetValue(requestId, out var entry) || entry.HostId != hostId || entry.ExpiresAt <= DateTime.UtcNow)
            throw new InvalidOperationException("This join request is no longer available.");
        Requests.TryRemove(requestId, out _);

        if (accept)
        {
            // Người xin đã thoát game / rớt mạng: đồng ý lúc này chỉ làm host chờ một người không bao giờ vào.
            var requester = await _presence.GetPresence(entry.RequesterId.ToString());
            if (requester == null || requester.Status == UserStatus.Offline)
                throw new InvalidOperationException("That player is no longer online.");

            var lobby = await _db.Lobbies.Include(x => x.Members)
                .FirstOrDefaultAsync(x => x.Id == entry.LobbyCode && x.Status == LobbyStatus.Pending);
            if (lobby == null || lobby.HostUserId != hostId)
                throw new InvalidOperationException("The room is no longer available.");
            if (lobby.Members.Count >= MaxMembers)
                throw new InvalidOperationException("Your room is full.");
            Approvals[(entry.RequesterId, entry.LobbyCode)] = DateTime.UtcNow.Add(ApprovalLifetime);
        }

        return new JoinRequestDecision(entry.RequesterId, entry.LobbyCode, accept);
    }

    public Task<Guid?> CancelAsync(Guid requesterId, Guid requestId)
    {
        if (Requests.TryGetValue(requestId, out var entry) && entry.RequesterId == requesterId)
        {
            Requests.TryRemove(requestId, out _);
            return Task.FromResult<Guid?>(entry.HostId);
        }
        return Task.FromResult<Guid?>(null);
    }

    public Task<IReadOnlyList<JoinRequestCancelled>> CancelAllAsync(Guid requesterId)
    {
        var cancelled = new List<JoinRequestCancelled>();
        foreach (var entry in Requests.Values)
            if (entry.RequesterId == requesterId && Requests.TryRemove(entry.Id, out _) && entry.ExpiresAt > DateTime.UtcNow)
                cancelled.Add(new JoinRequestCancelled(entry.Id, entry.HostId));
        return Task.FromResult<IReadOnlyList<JoinRequestCancelled>>(cancelled);
    }

    public async Task<bool> CanJoinAsync(Guid userId, string lobbyCode)
    {
        Prune();
        if (Approvals.TryGetValue((userId, lobbyCode), out var until) && until > DateTime.UtcNow)
            return true;

        // Đã là thành viên (vào lại/đồng bộ) hoặc đang có lời mời hợp lệ tới phòng này.
        if (await _db.LobbyMembers.AnyAsync(m => m.LobbyId == lobbyCode && m.UserId == userId))
            return true;

        var now = DateTime.UtcNow;
        return await _db.LobbyInvites.AnyAsync(i =>
            i.TargetUserId == userId && i.LobbyId == lobbyCode && i.Status == LobbyInviteStatus.Pending && i.ExpiresAt > now);
    }

    private static void Prune()
    {
        var now = DateTime.UtcNow;
        foreach (var pair in Requests)
            if (pair.Value.ExpiresAt <= now) Requests.TryRemove(pair.Key, out _);
        foreach (var pair in Approvals)
            if (pair.Value <= now) Approvals.TryRemove(pair.Key, out _);
    }
}
