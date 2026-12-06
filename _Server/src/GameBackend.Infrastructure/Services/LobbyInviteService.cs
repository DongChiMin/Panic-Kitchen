using GameBackend.Application.DTOs.Lobby;
using GameBackend.Application.Interfaces;
using GameBackend.Domain.Entities;
using GameBackend.Domain.Enums;
using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Infrastructure.Services;

public sealed class LobbyInviteService : ILobbyInviteService
{
    private static readonly TimeSpan InviteLifetime = TimeSpan.FromSeconds(10);
    private readonly GameDbContext _db;
    private readonly IPresenceTracker _presence;

    public LobbyInviteService(GameDbContext db, IPresenceTracker presence)
    {
        _db = db;
        _presence = presence;
    }

    public async Task<LobbyInviteDto> CreateAsync(Guid senderId, Guid targetUserId, string lobbyCode)
    {
        if (senderId == targetUserId)
            throw new InvalidOperationException("Cannot invite yourself.");

        var lobby = await _db.Lobbies.Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == lobbyCode && x.Status == LobbyStatus.Pending);
        if (lobby == null)
            throw new InvalidOperationException("Lobby is not available.");
        if (lobby.Members.All(x => x.UserId != senderId))
            throw new InvalidOperationException("Only lobby members can invite players.");
        if (lobby.Members.Count >= 4)
            throw new InvalidOperationException("Lobby is full.");
        if (lobby.Members.Any(x => x.UserId == targetUserId))
            throw new InvalidOperationException("That player is already in your lobby.");

        var target = await _db.Users.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == targetUserId && x.IsActive);
        if (target == null)
            throw new InvalidOperationException("Invited player was not found.");

        var presence = await _presence.GetPresence(targetUserId.ToString());
        if (presence == null || presence.Status == UserStatus.Offline)
            throw new InvalidOperationException("The invited player is offline.");

        var now = DateTime.UtcNow;
        var existing = await _db.LobbyInvites.Include(x => x.Sender)
            .Where(x => x.TargetUserId == targetUserId && x.SenderId == senderId && x.LobbyId == lobbyCode &&
                        x.Status == LobbyInviteStatus.Pending && x.ExpiresAt > now)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync();
        if (existing != null)
            return ToDto(existing, lobby);

        var sender = await _db.Users.FindAsync(senderId)
            ?? throw new InvalidOperationException("Inviting player was not found.");
        var invite = new LobbyInvite
        {
            SenderId = senderId,
            TargetUserId = targetUserId,
            LobbyId = lobbyCode,
            CreatedAt = now,
            ExpiresAt = now.Add(InviteLifetime)
        };
        _db.LobbyInvites.Add(invite);
        await _db.SaveChangesAsync();
        invite.Sender = sender;
        return ToDto(invite, lobby);
    }

    public async Task<IReadOnlyList<LobbyInviteDto>> GetPendingAsync(Guid targetUserId)
    {
        var now = DateTime.UtcNow;
        var invites = await _db.LobbyInvites
            .Include(x => x.Sender)
            .Include(x => x.Lobby).ThenInclude(x => x.Members)
            .Where(x => x.TargetUserId == targetUserId && x.Status == LobbyInviteStatus.Pending && x.ExpiresAt > now)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        var valid = new List<LobbyInviteDto>();
        foreach (var invite in invites)
        {
            if (invite.Lobby.Status != LobbyStatus.Pending || invite.Lobby.Members.Count >= 4)
            {
                invite.Status = LobbyInviteStatus.Expired;
                continue;
            }
            valid.Add(ToDto(invite, invite.Lobby));
        }
        await _db.SaveChangesAsync();
        return valid;
    }

    public async Task<Guid?> RejectAsync(Guid targetUserId, Guid inviteId)
    {
        var invite = await _db.LobbyInvites.FirstOrDefaultAsync(x =>
            x.Id == inviteId && x.TargetUserId == targetUserId && x.Status == LobbyInviteStatus.Pending);
        if (invite == null || invite.ExpiresAt <= DateTime.UtcNow)
            throw new InvalidOperationException("Invite is no longer available.");

        invite.Status = LobbyInviteStatus.Rejected;
        await _db.SaveChangesAsync();
        return invite.SenderId;
    }

    public async Task DismissAsync(Guid targetUserId, Guid inviteId)
    {
        var invite = await _db.LobbyInvites.FirstOrDefaultAsync(x =>
            x.Id == inviteId && x.TargetUserId == targetUserId && x.Status == LobbyInviteStatus.Pending);
        if (invite == null) return;
        invite.Status = invite.ExpiresAt <= DateTime.UtcNow
            ? LobbyInviteStatus.Expired
            : LobbyInviteStatus.Dismissed;
        await _db.SaveChangesAsync();
    }

    private static LobbyInviteDto ToDto(LobbyInvite invite, Lobby lobby) => new()
    {
        InviteId = invite.Id.ToString(),
        SenderId = invite.SenderId,
        SenderName = invite.Sender?.FullName ?? invite.Sender?.Email.Split('@')[0] ?? "Player",
        SenderAvatarUrl = invite.Sender?.AvatarUrl ?? string.Empty,
        LobbyCode = invite.LobbyId,
        StatusLobby = lobby.Status.ToString(),
        CurrentMembers = lobby.Members.Count,
        MaxMembers = 4,
        CreatedAt = invite.CreatedAt
    };
}
