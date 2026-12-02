using Microsoft.AspNetCore.Mvc;

namespace TrailKeeper.Web.Areas.Admin.Controllers;

public class DashboardController : AdminBaseController
{
    public IActionResult Index()
    {
        return View();
    }
}