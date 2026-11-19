using GameBackend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameBackend.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(e => e.Id);
        builder.HasIndex(e => e.Email).IsUnique();
        builder.HasIndex(e => e.DeletionScheduledAt).HasFilter("\"DeletionScheduledAt\" IS NOT NULL");
        builder.HasIndex(e => e.GoogleUid).IsUnique().HasFilter("\"GoogleUid\" IS NOT NULL");
        builder.Property(e => e.Email).IsRequired().HasMaxLength(255);
        builder.Property(e => e.FullName).HasMaxLength(50);
        builder.Property(e => e.AvatarUrl).HasMaxLength(500); // URL Cloudinary dài hơn
        builder.Property(e => e.Description).HasMaxLength(255);
        builder.Property(e => e.TotalPlayed).HasDefaultValue(0);
        builder.Property(e => e.TotalStars).HasDefaultValue(0);
    }
}
