namespace GameBackend.Domain.Entities;

public class Stage
{
    public string Id { get; set; } = string.Empty; // Mapped to stageId
    public int Level { get; set; }
    public int StageNumber { get; set; } // Mapped to stage
    public string? Description { get; set; }
    public int Time { get; set; }

    public ICollection<UserProgress> UserProgresses { get; set; } = new List<UserProgress>();
}
