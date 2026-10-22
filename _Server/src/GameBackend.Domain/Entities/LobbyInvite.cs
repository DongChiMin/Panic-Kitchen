using GameBackend.Domain.Enums;

namespace GameBackend.Domain.Entities;

public class LobbyInvite
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SenderId { get; set; }
    public Guid TargetUserId { get; set; }
    public string LobbyId { get; set; } = string.Empty;
    public LobbyInviteStatus Status { get; set; } = LobbyInviteStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddSeconds(10);

    public User Sender { get; set; } = null!;
    public User TargetUser { get; set; } = null!;
    public Lobby Lobby { get; set; } = null!;
}
