using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;

namespace TrailKeeper.Web.Areas.Admin.Controllers;

public class DashboardController : AdminBaseController
{
    private readonly IDashboardService dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        this.dashboardService = dashboardService;
    }

    public async Task<IActionResult> Index()
    {
        var model = await dashboardService.GetStatisticsAsync();
        return View(model);
    }
}