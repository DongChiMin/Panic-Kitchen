using GameBackend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameBackend.Infrastructure.Persistence.Configurations;

public class FriendRequestConfiguration : IEntityTypeConfiguration<FriendRequest>
{
    public void Configure(EntityTypeBuilder<FriendRequest> builder)
    {
        builder.HasKey(e => e.Id);
        
        builder.HasOne(e => e.Sender)
               .WithMany(u => u.FriendRequestsSent)
               .HasForeignKey(e => e.SenderId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Receiver)
               .WithMany(u => u.FriendRequestsReceived)
               .HasForeignKey(e => e.ReceiverId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
