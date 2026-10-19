namespace GameBackend.Application.DTOs.Leaderboard;

public class TopPlayerDto
{
    public int Rank { get; set; }
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public int MaxStage { get; set; }
    public int TotalStars { get; set; }
}
