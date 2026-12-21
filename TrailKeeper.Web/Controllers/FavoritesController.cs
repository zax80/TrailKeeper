using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;

namespace TrailKeeper.Web.Controllers;

[Authorize]
public class FavoritesController : Controller
{
    private readonly IFavoriteService favoriteService;

    public FavoritesController(IFavoriteService favoriteService)
    {
        this.favoriteService = favoriteService;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The user id claim is missing.");

    public async Task<IActionResult> Index()
    {
        var trails = await favoriteService.GetFavoritesAsync(CurrentUserId);
        return View(trails);
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(int trailId, string? returnUrl)
    {
        ToggleFavoriteResult result = await favoriteService.ToggleAsync(trailId, CurrentUserId);

        if (result == ToggleFavoriteResult.TrailNotFound)
        {
            return NotFound();
        }

        if (IsAjaxRequest())
        {
            var state = await favoriteService.GetButtonAsync(trailId, CurrentUserId);
            return Json(new { isFavorite = state.IsFavorite, favoritesCount = state.FavoritesCount });
        }

        TempData["Success"] = result == ToggleFavoriteResult.Added
            ? "Trail saved to your favorites."
            : "Trail removed from your favorites.";

        // Only local addresses are accepted, so the form cannot be used as an open redirect.
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Details", "Trails", new { id = trailId });
    }

    private bool IsAjaxRequest()
    {
        return string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.Ordinal);
    }
}