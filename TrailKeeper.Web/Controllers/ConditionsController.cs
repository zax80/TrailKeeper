using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Conditions;
using static TrailKeeper.GCommon.ApplicationConstants;

namespace TrailKeeper.Web.Controllers;

[Authorize]
public class ConditionsController : Controller
{
    private readonly IConditionReportService conditionReportService;

    public ConditionsController(IConditionReportService conditionReportService)
    {
        this.conditionReportService = conditionReportService;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The user id claim is missing.");

    [HttpPost]
    public async Task<IActionResult> Create(int trailId, ConditionReportFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(message => !string.IsNullOrEmpty(message))
                ?? "The report is not valid.";

            return RedirectToTrail(trailId);
        }

        var result = await conditionReportService.CreateAsync(trailId, CurrentUserId, model);

        switch (result)
        {
            case ConditionReportResult.TrailNotFound:
                return NotFound();
            case ConditionReportResult.TooSoon:
                TempData["Error"] = "You have already reported on this trail in the last 24 hours.";
                break;
            default:
                TempData["Success"] = "Thank you, your report helps other hikers.";
                break;
        }

        return RedirectToTrail(trailId);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        int? trailId = await conditionReportService.DeleteAsync(id, CurrentUserId, User.IsInRole(AdministratorRoleName));

        if (trailId == null)
        {
            return NotFound();
        }

        TempData["Success"] = "Report deleted.";
        return RedirectToTrail(trailId.Value);
    }

    private IActionResult RedirectToTrail(int trailId)
    {
        return RedirectToAction("Details", "Trails", new { id = trailId });
    }
}