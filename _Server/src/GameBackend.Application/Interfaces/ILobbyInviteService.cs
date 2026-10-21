using GameBackend.Application.DTOs.Lobby;

namespace GameBackend.Application.Interfaces;

public interface ILobbyInviteService
{
    Task<LobbyInviteDto> CreateAsync(Guid senderId, Guid targetUserId, string lobbyCode);
    Task<IReadOnlyList<LobbyInviteDto>> GetPendingAsync(Guid targetUserId);
    Task<Guid?> RejectAsync(Guid targetUserId, Guid inviteId);
    Task DismissAsync(Guid targetUserId, Guid inviteId);
}
