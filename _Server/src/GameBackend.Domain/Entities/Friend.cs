namespace GameBackend.Domain.Entities;

public class Friend
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public Guid UserId1 { get; set; }
    public User User1 { get; set; } = null!;

    public Guid UserId2 { get; set; }
    public User User2 { get; set; } = null!;

    public DateTime CreateAt { get; set; } = DateTime.UtcNow;
}
