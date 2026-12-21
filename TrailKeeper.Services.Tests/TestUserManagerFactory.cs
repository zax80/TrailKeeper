using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TrailKeeper.Data;
using static TrailKeeper.GCommon.ApplicationConstants;

namespace TrailKeeper.Services.Tests;

internal static class TestUserManagerFactory
{
    public static UserManager<IdentityUser> Create(TrailKeeperDbContext context)
    {
        var store = new UserStore<IdentityUser, IdentityRole, TrailKeeperDbContext>(context);

        return new UserManager<IdentityUser>(
            store,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<IdentityUser>(),
            Array.Empty<IUserValidator<IdentityUser>>(),
            Array.Empty<IPasswordValidator<IdentityUser>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            NullLogger<UserManager<IdentityUser>>.Instance);
    }

    public static void SeedRoles(TrailKeeperDbContext context)
    {
        context.Roles.AddRange(
            new IdentityRole { Id = AdministratorRoleId, Name = AdministratorRoleName, NormalizedName = AdministratorRoleName.ToUpperInvariant() },
            new IdentityRole { Id = UserRoleId, Name = UserRoleName, NormalizedName = UserRoleName.ToUpperInvariant() });

        context.SaveChanges();
    }
}