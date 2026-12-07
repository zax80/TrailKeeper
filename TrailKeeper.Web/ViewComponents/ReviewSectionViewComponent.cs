using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;
using static TrailKeeper.GCommon.ApplicationConstants;

namespace TrailKeeper.Web.ViewComponents;

public class ReviewSectionViewComponent : ViewComponent
{
    private readonly IReviewService reviewService;

    public ReviewSectionViewComponent(IReviewService reviewService)
    {
        this.reviewService = reviewService;
    }

    public async Task<IViewComponentResult> InvokeAsync(int trailId)
    {
        string? userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        bool isAdministrator = UserClaimsPrincipal.IsInRole(AdministratorRoleName);

        var model = await reviewService.GetSectionAsync(trailId, userId, isAdministrator);

        return View(model);
    }
}