using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TrailKeeper.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeedRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { "2d07826f-c194-45b7-9033-7e8b481f86d0", "d664c9be-c185-448d-be85-1e975d48075d", "Administrator", "ADMINISTRATOR" },
                    { "eb4d0ea2-0748-4606-a396-214c7700a034", "b2518b67-2d3e-4b41-8ece-9cceceee7d72", "User", "USER" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "2d07826f-c194-45b7-9033-7e8b481f86d0");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "eb4d0ea2-0748-4606-a396-214c7700a034");
        }
    }
}
