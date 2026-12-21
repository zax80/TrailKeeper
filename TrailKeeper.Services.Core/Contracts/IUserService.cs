using TrailKeeper.Web.ViewModels.Admin;
using TrailKeeper.Web.ViewModels.Shared;

namespace TrailKeeper.Services.Core.Contracts;

public interface IUserService
{
    Task<PagedResult<UserListItemViewModel>> GetPagedAsync(string? searchTerm, int page, string currentUserId);

    Task<UserActionResult> SetAdministratorAsync(string userId, bool isAdministrator, string currentUserId);

    Task<UserActionResult> SetLockedAsync(string userId, bool isLocked, string currentUserId);
}