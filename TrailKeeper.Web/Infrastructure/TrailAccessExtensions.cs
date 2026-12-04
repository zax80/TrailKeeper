using System.Security.Claims;
using TrailKeeper.Services.Core.Contracts;
using static TrailKeeper.GCommon.ApplicationConstants;

namespace TrailKeeper.Web.Infrastructure;

public static class TrailAccessExtensions
{
    public static async Task<bool> CanManageAsync(
        this ITrailService trailService, ClaimsPrincipal user, int trailId)
    {
        if (user.IsInRole(AdministratorRoleName))
        {
            return true;
        }

        string? userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        return userId != null && await trailService.IsCreatorAsync(trailId, userId);
    }
}