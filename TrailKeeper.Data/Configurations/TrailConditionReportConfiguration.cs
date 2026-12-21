using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrailKeeper.Data.Models;
using static TrailKeeper.GCommon.ValidationConstants;

namespace TrailKeeper.Data.Configurations;

public class TrailConditionReportConfiguration : IEntityTypeConfiguration<TrailConditionReport>
{
    public void Configure(EntityTypeBuilder<TrailConditionReport> builder)
    {
        builder.HasKey(r => r.Id);

        // Stored as text: readable in the database and safe if the enum is reordered later.
        builder.Property(r => r.Condition)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(r => r.Note)
            .HasMaxLength(ConditionNoteMaxLength);

        // Serves "the latest reports of a trail", the only query on this table.
        builder.HasIndex(r => new { r.TrailId, r.ReportedOn });

        builder.HasOne(r => r.Trail)
            .WithMany(t => t.ConditionReports)
            .HasForeignKey(r => r.TrailId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}