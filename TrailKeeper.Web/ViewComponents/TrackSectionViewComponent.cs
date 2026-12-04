using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.Infrastructure;
using TrailKeeper.Web.ViewModels.Tracks;

namespace TrailKeeper.Web.ViewComponents;

public class TrackSectionViewComponent : ViewComponent
{
    private readonly ITrackService trackService;
    private readonly ITrailService trailService;

    public TrackSectionViewComponent(ITrackService trackService, ITrailService trailService)
    {
        this.trackService = trackService;
        this.trailService = trailService;
    }

    public async Task<IViewComponentResult> InvokeAsync(int trailId)
    {
        var model = new TrackSectionViewModel
        {
            TrailId = trailId,
            Track = await trackService.GetInfoAsync(trailId),
            CanManage = UserClaimsPrincipal.Identity?.IsAuthenticated == true
                && await trailService.CanManageAsync(UserClaimsPrincipal, trailId)
        };

        return View(model);
    }
}