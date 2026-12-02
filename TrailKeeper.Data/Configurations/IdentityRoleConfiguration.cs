using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static TrailKeeper.GCommon.ApplicationConstants;

namespace TrailKeeper.Data.Configurations;

public class IdentityRoleConfiguration : IEntityTypeConfiguration<IdentityRole>
{
    public void Configure(EntityTypeBuilder<IdentityRole> entity)
    {
        entity.HasData(
            new IdentityRole
            {
                Id = AdministratorRoleId,
                Name = AdministratorRoleName,
                NormalizedName = AdministratorRoleName.ToUpperInvariant(),
                ConcurrencyStamp = "d664c9be-c185-448d-be85-1e975d48075d"
            },
            new IdentityRole
            {
                Id = UserRoleId,
                Name = UserRoleName,
                NormalizedName = UserRoleName.ToUpperInvariant(),
                ConcurrencyStamp = "b2518b67-2d3e-4b41-8ece-9cceceee7d72"
            });
    }
}