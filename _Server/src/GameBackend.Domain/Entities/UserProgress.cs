namespace GameBackend.Domain.Entities;

public class UserProgress
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public int MaxStage { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
