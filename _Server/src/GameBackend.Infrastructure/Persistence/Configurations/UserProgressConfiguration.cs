using GameBackend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameBackend.Infrastructure.Persistence.Configurations;

public class UserProgressConfiguration : IEntityTypeConfiguration<UserProgress>
{
    public void Configure(EntityTypeBuilder<UserProgress> builder)
    {
        builder.HasKey(e => e.Id);
        
        builder.HasOne(e => e.User)
               .WithMany(u => u.UserProgresses)
               .HasForeignKey(e => e.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Stage)
               .WithMany(s => s.UserProgresses)
               .HasForeignKey(e => e.StageId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
