using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static TrailKeeper.GCommon.ApplicationConstants;

namespace TrailKeeper.Data.Configurations;

public class IdentityUserConfiguration : IEntityTypeConfiguration<IdentityUser>
{
    private const string DemoEmail = "demo@trailkeeper.com";
    private const string AdminEmail = "admin@trailkeeper.com";

    public void Configure(EntityTypeBuilder<IdentityUser> entity)
    {
        // Passwords: Demo123 and Admin123. The hashes are precomputed so the seed stays
        // identical between migrations.
        entity.HasData(
            new IdentityUser
            {
                Id = DemoUserId,
                UserName = DemoEmail,
                NormalizedUserName = DemoEmail.ToUpperInvariant(),
                Email = DemoEmail,
                NormalizedEmail = DemoEmail.ToUpperInvariant(),
                EmailConfirmed = true,
                PasswordHash = "AQAAAAIAAYagAAAAEPjwYPbtsw0v5jjJfhj3e3lP31LZeo8va+zX4uQD4WU/1MnZzjCHuNZcb47ytQM+kw==",
                SecurityStamp = "8063f825-ff20-4aab-8306-d969872cf3fa",
                ConcurrencyStamp = "b344526c-778a-47c8-9a41-646e84ef1e54"
            },
            new IdentityUser
            {
                Id = AdminUserId,
                UserName = AdminEmail,
                NormalizedUserName = AdminEmail.ToUpperInvariant(),
                Email = AdminEmail,
                NormalizedEmail = AdminEmail.ToUpperInvariant(),
                EmailConfirmed = true,
                PasswordHash = "AQAAAAIAAYagAAAAEOfDN8Op8AusAm1EHqL5qf23HCs59R8RLJBPPHQXjZ7M0vhhtqv1Q0s8RnBkNF52HA==",
                SecurityStamp = "3dbb9582-1bc8-4db4-a1bc-727d9f61921a",
                ConcurrencyStamp = "f87f62c1-fbc5-4185-a9c5-3278c6019c11"
            });
    }
}