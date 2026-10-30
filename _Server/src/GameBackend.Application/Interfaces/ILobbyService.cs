using GameBackend.Application.DTOs.Lobby;

namespace GameBackend.Application.Interfaces;

public interface ILobbyService
{
    Task<LobbyResponse> CreateLobbyAsync(Guid hostUserId, CreateLobbyRequest request);
    Task<LobbyResponse> JoinLobbyAsync(Guid userId, string lobbyCode);
    Task LeaveLobbyAsync(Guid userId, string lobbyCode);
    Task<Guid> KickPlayerAsync(Guid hostUserId, string lobbyCode, string targetUserId);
    Task CloseLobbyAsync(Guid hostUserId, string lobbyCode);
    Task HeartbeatAsync(Guid hostUserId, string lobbyCode);
    Task SetMapAsync(Guid hostUserId, string lobbyCode, string selectedMap);
    Task StartGameAsync(Guid hostUserId, string lobbyCode);
    Task EndGameAsync(Guid hostUserId, string lobbyCode);
    Task SetReadyAsync(Guid userId, string lobbyCode, bool isReady);
    Task<LobbyResponse?> GetLobbyAsync(string lobbyCode);
    Task<LobbyResponse?> GetCurrentLobbyByUserAsync(Guid userId);
}
