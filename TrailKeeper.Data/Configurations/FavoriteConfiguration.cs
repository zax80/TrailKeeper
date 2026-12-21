using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailKeeper.Data.Models;

namespace TrailKeeper.Data.Configurations;

public class FavoriteConfiguration : IEntityTypeConfiguration<Favorite>
{
    public void Configure(EntityTypeBuilder<Favorite> builder)
    {
        // The composite key also guarantees that a trail is saved at most once per user.
        builder.HasKey(f => new { f.UserId, f.TrailId });

        builder.HasIndex(f => f.TrailId);

        builder.HasOne(f => f.Trail)
            .WithMany(t => t.Favorites)
            .HasForeignKey(f => f.TrailId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(f => f.User)
            .WithMany()
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}