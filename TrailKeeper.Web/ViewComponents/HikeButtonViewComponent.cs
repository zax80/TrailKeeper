using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;

namespace TrailKeeper.Web.ViewComponents;

public class HikeButtonViewComponent : ViewComponent
{
    private readonly IHikeService hikeService;

    public HikeButtonViewComponent(IHikeService hikeService)
    {
        this.hikeService = hikeService;
    }

    public async Task<IViewComponentResult> InvokeAsync(int trailId)
    {
        string? userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);

        return View(await hikeService.GetButtonAsync(trailId, userId));
    }
}