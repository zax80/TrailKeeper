using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static TrailKeeper.GCommon.ApplicationConstants;

namespace TrailKeeper.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AdministratorRoleName)]
public abstract class AdminBaseController : Controller
{
}