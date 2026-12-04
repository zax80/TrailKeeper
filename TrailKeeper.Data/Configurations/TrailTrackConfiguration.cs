using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailKeeper.Data.Models;
using static TrailKeeper.GCommon.ValidationConstants;

namespace TrailKeeper.Data.Configurations;

public class TrailTrackConfiguration : IEntityTypeConfiguration<TrailTrack>
{
    public void Configure(EntityTypeBuilder<TrailTrack> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.FileName)
            .IsRequired()
            .HasMaxLength(TrackFileNameMaxLength);

        builder.Property(t => t.PointsJson)
            .IsRequired();

        builder.Property(t => t.DistanceKm)
            .HasPrecision(7, 2);

        builder.HasIndex(t => t.TrailId)
            .IsUnique();

        builder.HasOne(t => t.Trail)
            .WithOne(t => t.Track)
            .HasForeignKey<TrailTrack>(t => t.TrailId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}