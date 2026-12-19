namespace GameBackend.Domain.Entities;
public class UserProgress
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>ID lượt chơi do client sinh, chống ghi trùng khi gửi lại.</summary>
    public Guid? ClientResultId { get; set; }

    public string StageId { get; set; } = string.Empty;
    public Stage Stage { get; set; } = null!;

    public int Score { get; set; }
    public int StarCollected { get; set; }


    public int PlayTime { get; set; }

    public DateTime PlayedAt { get; set; } = DateTime.UtcNow;
}