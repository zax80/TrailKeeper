using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Hikes;

namespace TrailKeeper.Web.Controllers;

[Authorize]
public class HikesController : Controller
{
    private readonly IHikeService hikeService;

    public HikesController(IHikeService hikeService)
    {
        this.hikeService = hikeService;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The user id claim is missing.");

    public async Task<IActionResult> Index()
    {
        var model = await hikeService.GetMyHikesAsync(CurrentUserId);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Log(int trailId, HikeFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please choose a valid date.";
            return RedirectToTrail(trailId);
        }

        var result = await hikeService.LogAsync(trailId, CurrentUserId, model);

        if (result == HikeLogResult.TrailNotFound)
        {
            return NotFound();
        }

        if (result == HikeLogResult.Logged)
        {
            TempData["Success"] = "Hike added to your log.";
        }
        else
        {
            TempData["Error"] = result switch
            {
                HikeLogResult.DateInFuture => "The date can't be in the future.",
                HikeLogResult.DateTooOld => "Please choose a date after 1950.",
                HikeLogResult.AlreadyLogged => "This hike is already in your log for that day.",
                _ => "The hike could not be logged."
            };
        }

        return RedirectToTrail(trailId);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await hikeService.DeleteAsync(id, CurrentUserId))
        {
            return NotFound();
        }

        TempData["Success"] = "Hike removed from your log.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult RedirectToTrail(int trailId)
    {
        return RedirectToAction("Details", "Trails", new { id = trailId });
    }
}