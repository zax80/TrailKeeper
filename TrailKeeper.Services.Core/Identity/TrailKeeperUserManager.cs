using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using static TrailKeeper.GCommon.ApplicationConstants;

namespace TrailKeeper.Services.Core.Identity;

public class TrailKeeperUserManager : UserManager<IdentityUser>
{
    public TrailKeeperUserManager(
        IUserStore<IdentityUser> store,
        IOptions<IdentityOptions> optionsAccessor,
        IPasswordHasher<IdentityUser> passwordHasher,
        IEnumerable<IUserValidator<IdentityUser>> userValidators,
        IEnumerable<IPasswordValidator<IdentityUser>> passwordValidators,
        ILookupNormalizer keyNormalizer,
        IdentityErrorDescriber errors,
        IServiceProvider services,
        ILogger<UserManager<IdentityUser>> logger)
        : base(store, optionsAccessor, passwordHasher, userValidators,
               passwordValidators, keyNormalizer, errors, services, logger)
    {
    }

    public override async Task<IdentityResult> CreateAsync(IdentityUser user, string password)
    {
        IdentityResult result = await base.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            return result;
        }

        return await AddToRoleAsync(user, UserRoleName);
    }
}