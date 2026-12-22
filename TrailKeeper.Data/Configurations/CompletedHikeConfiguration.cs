using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailKeeper.Data.Models;

namespace TrailKeeper.Data.Configurations;

public class CompletedHikeConfiguration : IEntityTypeConfiguration<CompletedHike>
{
    public void Configure(EntityTypeBuilder<CompletedHike> builder)
    {
        builder.HasKey(h => h.Id);

        // The same trail can be hiked again, but logging it twice for one day is a mistake.
        // The index also serves "the hikes of a user", which starts with UserId.
        builder.HasIndex(h => new { h.UserId, h.TrailId, h.HikedOn })
            .IsUnique();

        builder.HasIndex(h => h.TrailId);

        builder.HasOne(h => h.Trail)
            .WithMany(t => t.CompletedHikes)
            .HasForeignKey(h => h.TrailId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(h => h.User)
            .WithMany()
            .HasForeignKey(h => h.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}