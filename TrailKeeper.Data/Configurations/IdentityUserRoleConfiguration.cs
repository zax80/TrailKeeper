using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static TrailKeeper.GCommon.ApplicationConstants;

namespace TrailKeeper.Data.Configurations;

public class IdentityUserRoleConfiguration : IEntityTypeConfiguration<IdentityUserRole<string>>
{
    public void Configure(EntityTypeBuilder<IdentityUserRole<string>> entity)
    {
        entity.HasData(
            new IdentityUserRole<string> { UserId = AdminUserId, RoleId = AdministratorRoleId },
            new IdentityUserRole<string> { UserId = DemoUserId, RoleId = UserRoleId });
    }
}
