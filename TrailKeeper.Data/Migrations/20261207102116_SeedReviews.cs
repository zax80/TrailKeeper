using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TrailKeeper.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeedReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Reviews",
                columns: new[] { "Id", "Comment", "CreatedOn", "Rating", "TrailId", "UserId" },
                values: new object[,]
                {
                    { 1, "Clear marking and great views from the top. Start early to avoid the crowds.", new DateTime(2026, 11, 14, 9, 30, 0, 0, DateTimeKind.Utc), 5, 1, "ef12af2b-c21d-429b-8f25-01cd5d993437" },
                    { 2, "Steep in the last part, but worth it. Bring enough water.", new DateTime(2026, 11, 16, 14, 10, 0, 0, DateTimeKind.Utc), 4, 1, "d74fc90e-cd8e-4e1d-936f-9cb3df7fda63" },
                    { 3, "A relaxed walk with a nice picnic spot halfway.", new DateTime(2026, 11, 18, 11, 0, 0, 0, DateTimeKind.Utc), 4, 2, "ef12af2b-c21d-429b-8f25-01cd5d993437" },
                    { 4, "Pretty, but muddy after rain. Good boots are a must.", new DateTime(2026, 11, 20, 16, 45, 0, 0, DateTimeKind.Utc), 3, 3, "d74fc90e-cd8e-4e1d-936f-9cb3df7fda63" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Reviews",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Reviews",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Reviews",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Reviews",
                keyColumn: "Id",
                keyValue: 4);
        }
    }
}
