using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrailKeeper.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTrackStartPoint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "StartElevation",
                table: "TrailTracks",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "StartLatitude",
                table: "TrailTracks",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "StartLongitude",
                table: "TrailTracks",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            // Existing routes: copy the first point out of the stored JSON.
            migrationBuilder.Sql("""
                UPDATE [TrailTracks]
                SET [StartLatitude] = CAST(JSON_VALUE([PointsJson], '$[0][0]') AS float),
                    [StartLongitude] = CAST(JSON_VALUE([PointsJson], '$[0][1]') AS float),
                    [StartElevation] = CAST(JSON_VALUE([PointsJson], '$[0][2]') AS float)
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StartElevation",
                table: "TrailTracks");

            migrationBuilder.DropColumn(
                name: "StartLatitude",
                table: "TrailTracks");

            migrationBuilder.DropColumn(
                name: "StartLongitude",
                table: "TrailTracks");
        }
    }
}
