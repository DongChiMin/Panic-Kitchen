namespace GameBackend.Domain.Entities;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid(); // Maps to userId
    public string Email { get; set; } = string.Empty;
    public string? PasswordHash { get; set; } // Maps to password
    public string? FullName { get; set; } // Maps to fullname
    public string? AvatarUrl { get; set; }
    public string? Description { get; set; }
    public string? GoogleUid { get; set; } // Maps to googleId
    public int MaxStage { get; set; } = 1;
    public int TotalPlayed { get; set; } = 0;  // Tổng lượt chơi
    public int TotalStars { get; set; } = 0;   // Tổng số sao
    public DateTime CreateAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
    public DateTime? DeletionScheduledAt { get; set; }
    public Guid CurrentLoginSessionId { get; set; }
    public string? RecoveryLobbyCode { get; set; }
    public DateTime? RecoveryExpiresAt { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public GameBackend.Domain.Enums.UserStatus Status { get; set; } = GameBackend.Domain.Enums.UserStatus.Offline;

    // Navigation properties
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    
    // For Friend relationship (UserId1 or UserId2)
    public ICollection<Friend> FriendsAsUser1 { get; set; } = new List<Friend>();
    public ICollection<Friend> FriendsAsUser2 { get; set; } = new List<Friend>();

    public ICollection<FriendRequest> FriendRequestsSent { get; set; } = new List<FriendRequest>();
    public ICollection<FriendRequest> FriendRequestsReceived { get; set; } = new List<FriendRequest>();
    
    public ICollection<UserProgress> UserProgresses { get; set; } = new List<UserProgress>();
}
