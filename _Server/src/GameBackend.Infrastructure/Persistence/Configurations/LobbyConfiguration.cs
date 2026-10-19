using GameBackend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameBackend.Infrastructure.Persistence.Configurations;

public class LobbyConfiguration : IEntityTypeConfiguration<Lobby>
{
    public void Configure(EntityTypeBuilder<Lobby> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("CK_Lobbies_MaxPlayers_Four", "\"MaxPlayers\" = 4"));
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasMaxLength(6).IsRequired();
        builder.Property(e => e.RelayJoinCode).HasMaxLength(50);
        builder.Property(e => e.SelectedMap).HasMaxLength(100);
        builder.Property(e => e.MaxPlayers).HasDefaultValue(4);
        builder.Property(e => e.Status)
               .HasConversion<string>()
               .HasMaxLength(20);

        // Index để heartbeat cleanup scan nhanh theo Status + LastHeartbeatAt
        builder.HasIndex(e => new { e.Status, e.LastHeartbeatAt });

        builder.HasOne(e => e.Host)
               .WithMany()
               .HasForeignKey(e => e.HostUserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
