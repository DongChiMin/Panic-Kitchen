using GameBackend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameBackend.Infrastructure.Persistence.Configurations;

public class LobbyMemberConfiguration : IEntityTypeConfiguration<LobbyMember>
{
    public void Configure(EntityTypeBuilder<LobbyMember> builder)
    {
        builder.HasKey(e => e.Id);

        // Index theo LobbyId để truy vấn danh sách thành viên nhanh
        builder.HasIndex(e => e.LobbyId);

        // Ràng buộc mỗi user chỉ xuất hiện 1 lần trong 1 phiên phòng
        builder.HasIndex(e => new { e.LobbyId, e.SessionId, e.UserId }).IsUnique();
        builder.HasIndex(e => new { e.LobbyId, e.UserId }).IsUnique();
        builder.HasIndex(e => e.UserId).HasDatabaseName("IX_LobbyMembers_UserId_Unique").IsUnique();

        builder.HasOne(e => e.Lobby)
               .WithMany(l => l.Members)
               .HasForeignKey(e => e.LobbyId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.User)
               .WithMany()
               .HasForeignKey(e => e.UserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
