using GameBackend.Application.DTOs.Lobby;

namespace GameBackend.Application.Interfaces;

public sealed record JoinRequestCreated(LobbyInviteDto Dto, Guid HostId);
public sealed record JoinRequestDecision(Guid RequesterId, string LobbyCode, bool Accepted);

/// <summary>Người chơi phải được host đồng ý (hoặc có lời mời) mới được vào phòng.</summary>
public interface IJoinRequestService
{
    Task<JoinRequestCreated> CreateAsync(Guid requesterId, string lobbyCode);
    Task<JoinRequestDecision> RespondAsync(Guid hostId, Guid requestId, bool accept);
    Task<Guid?> CancelAsync(Guid requesterId, Guid requestId);
    Task<bool> CanJoinAsync(Guid userId, string lobbyCode);
}
