namespace GameBackend.Domain.Entities;

public class LobbyMember
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string LobbyId { get; set; } = string.Empty;
    public Guid SessionId { get; set; }
    public Guid UserId { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    public bool IsReady { get; set; }

    public Lobby Lobby { get; set; } = null!;
    public User User { get; set; } = null!;
}
