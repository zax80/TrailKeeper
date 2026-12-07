using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Reviews;
using static TrailKeeper.GCommon.ApplicationConstants;

namespace TrailKeeper.Web.Controllers;

[Authorize]
public class ReviewsController : Controller
{
    private readonly IReviewService reviewService;

    public ReviewsController(IReviewService reviewService)
    {
        this.reviewService = reviewService;
    }

    // The author always comes from the authentication cookie, never from the submitted form.
    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The user id claim is missing.");

    [HttpPost]
    public async Task<IActionResult> Create(int trailId, ReviewFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(message => !string.IsNullOrEmpty(message))
                ?? "The review is not valid.";

            return RedirectToTrail(trailId);
        }

        bool created = await reviewService.CreateAsync(trailId, CurrentUserId, model);

        if (created)
        {
            TempData["Success"] = "Thank you for your review.";
        }
        else
        {
            TempData["Error"] = "You have already reviewed this trail, or it no longer exists.";
        }

        return RedirectToTrail(trailId);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        int? trailId = await reviewService.DeleteAsync(id, CurrentUserId, User.IsInRole(AdministratorRoleName));

        if (trailId == null)
        {
            return NotFound();
        }

        TempData["Success"] = "Review deleted.";
        return RedirectToTrail(trailId.Value);
    }

    private IActionResult RedirectToTrail(int trailId)
    {
        return RedirectToAction("Details", "Trails", new { id = trailId });
    }
}