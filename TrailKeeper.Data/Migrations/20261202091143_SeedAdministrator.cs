using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrailKeeper.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeedAdministrator : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AspNetUserRoles",
                columns: new[] { "RoleId", "UserId" },
                values: new object[] { "eb4d0ea2-0748-4606-a396-214c7700a034", "ef12af2b-c21d-429b-8f25-01cd5d993437" });

            migrationBuilder.InsertData(
                table: "AspNetUsers",
                columns: new[] { "Id", "AccessFailedCount", "ConcurrencyStamp", "Email", "EmailConfirmed", "LockoutEnabled", "LockoutEnd", "NormalizedEmail", "NormalizedUserName", "PasswordHash", "PhoneNumber", "PhoneNumberConfirmed", "SecurityStamp", "TwoFactorEnabled", "UserName" },
                values: new object[] { "d74fc90e-cd8e-4e1d-936f-9cb3df7fda63", 0, "f87f62c1-fbc5-4185-a9c5-3278c6019c11", "admin@trailkeeper.com", true, false, null, "ADMIN@TRAILKEEPER.COM", "ADMIN@TRAILKEEPER.COM", "AQAAAAIAAYagAAAAEOfDN8Op8AusAm1EHqL5qf23HCs59R8RLJBPPHQXjZ7M0vhhtqv1Q0s8RnBkNF52HA==", null, false, "3dbb9582-1bc8-4db4-a1bc-727d9f61921a", false, "admin@trailkeeper.com" });

            migrationBuilder.InsertData(
                table: "AspNetUserRoles",
                columns: new[] { "RoleId", "UserId" },
                values: new object[] { "2d07826f-c194-45b7-9033-7e8b481f86d0", "d74fc90e-cd8e-4e1d-936f-9cb3df7fda63" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AspNetUserRoles",
                keyColumns: new[] { "RoleId", "UserId" },
                keyValues: new object[] { "2d07826f-c194-45b7-9033-7e8b481f86d0", "d74fc90e-cd8e-4e1d-936f-9cb3df7fda63" });

            migrationBuilder.DeleteData(
                table: "AspNetUserRoles",
                keyColumns: new[] { "RoleId", "UserId" },
                keyValues: new object[] { "eb4d0ea2-0748-4606-a396-214c7700a034", "ef12af2b-c21d-429b-8f25-01cd5d993437" });

            migrationBuilder.DeleteData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "d74fc90e-cd8e-4e1d-936f-9cb3df7fda63");
        }
    }
}
