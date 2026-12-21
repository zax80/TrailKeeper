using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;
using static TrailKeeper.GCommon.ApplicationConstants;

namespace TrailKeeper.Web.ViewComponents;

public class ConditionSectionViewComponent : ViewComponent
{
    private readonly IConditionReportService conditionReportService;

    public ConditionSectionViewComponent(IConditionReportService conditionReportService)
    {
        this.conditionReportService = conditionReportService;
    }

    public async Task<IViewComponentResult> InvokeAsync(int trailId)
    {
        string? userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        bool isAdministrator = UserClaimsPrincipal.IsInRole(AdministratorRoleName);

        var model = await conditionReportService.GetSectionAsync(trailId, userId, isAdministrator);

        return View(model);
    }
}