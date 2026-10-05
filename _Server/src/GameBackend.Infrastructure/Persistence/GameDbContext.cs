using GameBackend.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Infrastructure.Persistence;

public class GameDbContext : DbContext
{
    public GameDbContext(DbContextOptions<GameDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;
    public DbSet<Friend> Friends { get; set; } = null!;
    public DbSet<FriendRequest> FriendRequests { get; set; } = null!;
    public DbSet<Stage> Stages { get; set; } = null!;
    public DbSet<UserProgress> UserProgresses { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.GoogleUid).IsUnique().HasFilter("\"GoogleUid\" IS NOT NULL");
            entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
            entity.Property(e => e.FullName).HasMaxLength(50);
            entity.Property(e => e.AvatarUrl).HasMaxLength(500); // URL Cloudinary dài hơn
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.TotalPlayed).HasDefaultValue(0);
            entity.Property(e => e.TotalStars).HasDefaultValue(0);
        });

        // RefreshToken
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.User)
                  .WithMany(u => u.RefreshTokens)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Friend
        modelBuilder.Entity<Friend>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.HasOne(e => e.User1)
                  .WithMany(u => u.FriendsAsUser1)
                  .HasForeignKey(e => e.UserId1)
                  .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.User2)
                  .WithMany(u => u.FriendsAsUser2)
                  .HasForeignKey(e => e.UserId2)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // FriendRequest
        modelBuilder.Entity<FriendRequest>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.HasOne(e => e.Sender)
                  .WithMany(u => u.FriendRequestsSent)
                  .HasForeignKey(e => e.SenderId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Receiver)
                  .WithMany(u => u.FriendRequestsReceived)
                  .HasForeignKey(e => e.ReceiverId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Stage
        modelBuilder.Entity<Stage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Description).HasMaxLength(255);
        });

        // UserProgress
        modelBuilder.Entity<UserProgress>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.HasOne(e => e.User)
                  .WithMany(u => u.UserProgresses)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Stage)
                  .WithMany(s => s.UserProgresses)
                  .HasForeignKey(e => e.StageId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
