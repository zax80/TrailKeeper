using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailKeeper.Data.Models;
using static TrailKeeper.GCommon.ValidationConstants;

namespace TrailKeeper.Data.Configurations;

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Comment)
            .IsRequired()
            .HasMaxLength(ReviewCommentMaxLength);

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Reviews_Rating",
            $"[Rating] BETWEEN {ReviewRatingMin} AND {ReviewRatingMax}"));

        // One review per user and trail, enforced by the database as well.
        builder.HasIndex(r => new { r.TrailId, r.UserId })
            .IsUnique();

        builder.HasOne(r => r.Trail)
            .WithMany(t => t.Reviews)
            .HasForeignKey(r => r.TrailId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}