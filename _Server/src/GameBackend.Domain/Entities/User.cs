namespace GameBackend.Domain.Entities;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<Friend> Friends { get; set; } = new List<Friend>();
    public ICollection<FriendRequest> FriendRequestsSent { get; set; } = new List<FriendRequest>();
    public ICollection<FriendRequest> FriendRequestsReceived { get; set; } = new List<FriendRequest>();
    public UserProgress? Progress { get; set; }
    public ICollection<StageScore> StageScores { get; set; } = new List<StageScore>();
}
