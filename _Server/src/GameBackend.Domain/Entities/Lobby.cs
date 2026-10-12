using GameBackend.Domain.Enums;

namespace GameBackend.Domain.Entities;

public class Lobby
{
    public string Id { get; set; } = string.Empty;
    public Guid SessionId { get; set; } = Guid.NewGuid();
    public Guid HostUserId { get; set; }
    public string? RelayJoinCode { get; set; }
    public LobbyStatus Status { get; set; } = LobbyStatus.Pending;
    public string? SelectedMap { get; set; }
    public int MaxPlayers { get; set; } = 4;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastHeartbeatAt { get; set; } = DateTime.UtcNow;

    public User Host { get; set; } = null!;
    public ICollection<LobbyMember> Members { get; set; } = new List<LobbyMember>();
}
