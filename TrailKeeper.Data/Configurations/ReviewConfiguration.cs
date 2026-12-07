using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailKeeper.Data.Models;
using static TrailKeeper.GCommon.ValidationConstants;
using static TrailKeeper.GCommon.ApplicationConstants;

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

        builder.HasData(
            new Review
            {
                Id = 1,
                TrailId = 1,
                UserId = DemoUserId,
                Rating = 5,
                Comment = "Clear marking and great views from the top. Start early to avoid the crowds.",
                CreatedOn = new DateTime(2026, 11, 14, 9, 30, 0, DateTimeKind.Utc)
            },
            new Review
            {
                Id = 2,
                TrailId = 1,
                UserId = AdminUserId,
                Rating = 4,
                Comment = "Steep in the last part, but worth it. Bring enough water.",
                CreatedOn = new DateTime(2026, 11, 16, 14, 10, 0, DateTimeKind.Utc)
            },
            new Review
            {
                Id = 3,
                TrailId = 2,
                UserId = DemoUserId,
                Rating = 4,
                Comment = "A relaxed walk with a nice picnic spot halfway.",
                CreatedOn = new DateTime(2026, 11, 18, 11, 0, 0, DateTimeKind.Utc)
            },
            new Review
            {
                Id = 4,
                TrailId = 3,
                UserId = AdminUserId,
                Rating = 3,
                Comment = "Pretty, but muddy after rain. Good boots are a must.",
                CreatedOn = new DateTime(2026, 11, 20, 16, 45, 0, DateTimeKind.Utc)
            });
    }
}