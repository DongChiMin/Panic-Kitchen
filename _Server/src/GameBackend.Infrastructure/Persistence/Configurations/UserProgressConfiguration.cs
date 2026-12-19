using GameBackend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameBackend.Infrastructure.Persistence.Configurations;

public class UserProgressConfiguration : IEntityTypeConfiguration<UserProgress>
{
    public void Configure(EntityTypeBuilder<UserProgress> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Score).HasDefaultValue(0);
        builder.Property(e => e.StarCollected).HasDefaultValue(0);
        builder.Property(e => e.PlayTime).HasDefaultValue(0);
        builder.Property(e => e.PlayedAt).HasDefaultValueSql("now()");

        builder.HasOne(e => e.User)
               .WithMany(u => u.UserProgresses)
               .HasForeignKey(e => e.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Stage)
               .WithMany(s => s.UserProgresses)
               .HasForeignKey(e => e.StageId)
               .OnDelete(DeleteBehavior.Cascade);

        // Index giúp truy vấn best-record theo (UserId, StageId) nhanh hơn
        builder.HasIndex(e => new { e.UserId, e.StageId });

        // NULL (bản ghi cũ) không bị tính trùng trong unique index của PostgreSQL.
        builder.HasIndex(e => new { e.UserId, e.ClientResultId }).IsUnique();
    }
}
