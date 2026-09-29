namespace GameBackend.Domain.Entities;

public class StageScore
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public int StageId { get; set; }
    public int HighScore { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
