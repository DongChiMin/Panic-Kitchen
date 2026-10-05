namespace GameBackend.Domain.Entities;

public enum FriendRequestStatus
{
    Pending,
    Accepted,
    Rejected,
    Blocked
}

public class FriendRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid SenderId { get; set; }
    public User Sender { get; set; } = null!;

    public Guid ReceiverId { get; set; }
    public User Receiver { get; set; } = null!;

    public string? Body { get; set; }
    public FriendRequestStatus Status { get; set; } = FriendRequestStatus.Pending;
    public DateTime CreateAt { get; set; } = DateTime.UtcNow;
}
