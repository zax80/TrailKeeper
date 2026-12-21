using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Admin;

namespace TrailKeeper.Web.Areas.Admin.Controllers;

public class UsersController : AdminBaseController
{
    private readonly IUserService userService;

    public UsersController(IUserService userService)
    {
        this.userService = userService;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The user id claim is missing.");

    public async Task<IActionResult> Index(string? searchTerm, int page = 1)
    {
        var model = new UserIndexViewModel
        {
            SearchTerm = searchTerm,
            Users = await userService.GetPagedAsync(searchTerm, page, CurrentUserId)
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> SetAdministrator(string id, bool value, string? searchTerm, int page = 1)
    {
        var result = await userService.SetAdministratorAsync(id, value, CurrentUserId);

        ShowResult(result, value ? "The user is now an administrator." : "The administrator role was removed.");
        return RedirectToAction(nameof(Index), new { searchTerm, page });
    }

    [HttpPost]
    public async Task<IActionResult> SetLocked(string id, bool value, string? searchTerm, int page = 1)
    {
        var result = await userService.SetLockedAsync(id, value, CurrentUserId);

        ShowResult(result, value ? "The account was blocked." : "The account was unblocked.");
        return RedirectToAction(nameof(Index), new { searchTerm, page });
    }

    private void ShowResult(UserActionResult result, string successMessage)
    {
        if (result == UserActionResult.Done)
        {
            TempData["Success"] = successMessage;
            return;
        }

        TempData["Error"] = result switch
        {
            UserActionResult.UserNotFound => "The user no longer exists.",
            UserActionResult.CannotChangeOwnAccount => "You cannot change your own account.",
            UserActionResult.LastAdministrator => "The last administrator cannot lose the role.",
            UserActionResult.AdministratorCannotBeLocked => "Remove the administrator role before blocking this account.",
            _ => "The action could not be completed."
        };
    }
}