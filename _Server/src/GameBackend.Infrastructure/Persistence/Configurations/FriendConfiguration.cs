using GameBackend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameBackend.Infrastructure.Persistence.Configurations;

public class FriendConfiguration : IEntityTypeConfiguration<Friend>
{
    public void Configure(EntityTypeBuilder<Friend> builder)
    {
        builder.HasKey(e => e.Id);
        
        builder.HasOne(e => e.User1)
               .WithMany(u => u.FriendsAsUser1)
               .HasForeignKey(e => e.UserId1)
               .OnDelete(DeleteBehavior.Cascade);
        
        builder.HasOne(e => e.User2)
               .WithMany(u => u.FriendsAsUser2)
               .HasForeignKey(e => e.UserId2)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
