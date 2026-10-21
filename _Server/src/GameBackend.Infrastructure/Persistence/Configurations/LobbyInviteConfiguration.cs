using GameBackend.Domain.Entities;
using GameBackend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameBackend.Infrastructure.Persistence.Configurations;

public class LobbyInviteConfiguration : IEntityTypeConfiguration<LobbyInvite>
{
    public void Configure(EntityTypeBuilder<LobbyInvite> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => new { x.TargetUserId, x.Status, x.ExpiresAt });
        builder.HasOne(x => x.Sender).WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.TargetUser).WithMany().HasForeignKey(x => x.TargetUserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Lobby).WithMany().HasForeignKey(x => x.LobbyId).OnDelete(DeleteBehavior.Cascade);
    }
}
