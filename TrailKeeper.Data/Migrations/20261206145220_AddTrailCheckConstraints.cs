using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrailKeeper.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTrailCheckConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_Trails_ElevationGainM",
                table: "Trails",
                sql: "[ElevationGainM] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Trails_LengthKm",
                table: "Trails",
                sql: "[LengthKm] > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Trails_ElevationGainM",
                table: "Trails");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Trails_LengthKm",
                table: "Trails");
        }
    }
}
