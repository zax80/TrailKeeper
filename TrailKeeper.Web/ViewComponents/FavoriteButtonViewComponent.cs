using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;

namespace TrailKeeper.Web.ViewComponents;

public class FavoriteButtonViewComponent : ViewComponent
{
    private readonly IFavoriteService favoriteService;

    public FavoriteButtonViewComponent(IFavoriteService favoriteService)
    {
        this.favoriteService = favoriteService;
    }

    public async Task<IViewComponentResult> InvokeAsync(int trailId)
    {
        string? userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);

        var model = await favoriteService.GetButtonAsync(trailId, userId);

        return View(model);
    }
}