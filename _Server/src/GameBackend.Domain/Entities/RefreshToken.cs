namespace GameBackend.Domain.Entities;

public class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid LoginSessionId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpDate { get; set; }
    public DateTime CreateAt { get; set; } = DateTime.UtcNow;
    public bool IsRevoked { get; set; }

    public User User { get; set; } = null!;
}
