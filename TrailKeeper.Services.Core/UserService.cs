using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Admin;
using TrailKeeper.Web.ViewModels.Shared;
using static TrailKeeper.GCommon.ApplicationConstants;
using static TrailKeeper.GCommon.ValidationConstants;

namespace TrailKeeper.Services.Core;

public class UserService : IUserService
{
    private const int PageSize = 20;

    private readonly TrailKeeperDbContext dbContext;
    private readonly UserManager<IdentityUser> userManager;

    public UserService(TrailKeeperDbContext dbContext, UserManager<IdentityUser> userManager)
    {
        this.dbContext = dbContext;
        this.userManager = userManager;
    }

    public async Task<PagedResult<UserListItemViewModel>> GetPagedAsync(string? searchTerm, int page, string currentUserId)
    {
        IQueryable<IdentityUser> users = dbContext.Users.AsNoTracking();

        string? term = NormalizeSearchTerm(searchTerm);
        if (term != null)
        {
            users = users.Where(u => u.Email != null && u.Email.Contains(term));
        }

        int totalCount = await users.CountAsync();
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        int currentPage = Math.Clamp(page, 1, totalPages);
        DateTimeOffset now = DateTimeOffset.UtcNow;

        List<UserListItemViewModel> items = await users
            .OrderBy(u => u.Email)
            .ThenBy(u => u.Id)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(u => new UserListItemViewModel
            {
                Id = u.Id,
                Email = u.Email ?? u.UserName ?? u.Id,
                IsAdministrator = dbContext.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == AdministratorRoleId),
                IsLockedOut = u.LockoutEnd != null && u.LockoutEnd > now,
                TrailsCount = dbContext.Trails.Count(t => t.CreatorId == u.Id),
                ReviewsCount = dbContext.Reviews.Count(r => r.UserId == u.Id),
                IsCurrentUser = u.Id == currentUserId
            })
            .ToListAsync();

        return new PagedResult<UserListItemViewModel>
        {
            Items = items,
            Page = currentPage,
            PageSize = PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<UserActionResult> SetAdministratorAsync(string userId, bool isAdministrator, string currentUserId)
    {
        if (userId == currentUserId)
        {
            return UserActionResult.CannotChangeOwnAccount;
        }

        IdentityUser? user = await userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return UserActionResult.UserNotFound;
        }

        bool isAdministratorNow = await userManager.IsInRoleAsync(user, AdministratorRoleName);
        if (isAdministratorNow == isAdministrator)
        {
            return UserActionResult.Done;
        }

        if (isAdministrator)
        {
            EnsureSucceeded(await userManager.AddToRoleAsync(user, AdministratorRoleName));
        }
        else
        {
            var administrators = await userManager.GetUsersInRoleAsync(AdministratorRoleName);
            if (administrators.Count <= 1)
            {
                return UserActionResult.LastAdministrator;
            }

            EnsureSucceeded(await userManager.RemoveFromRoleAsync(user, AdministratorRoleName));
        }

        // A new security stamp makes the user's cookie refresh, so the role change applies without a new login.
        EnsureSucceeded(await userManager.UpdateSecurityStampAsync(user));
        return UserActionResult.Done;
    }

    public async Task<UserActionResult> SetLockedAsync(string userId, bool isLocked, string currentUserId)
    {
        if (userId == currentUserId)
        {
            return UserActionResult.CannotChangeOwnAccount;
        }

        IdentityUser? user = await userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return UserActionResult.UserNotFound;
        }

        if (isLocked && await userManager.IsInRoleAsync(user, AdministratorRoleName))
        {
            return UserActionResult.AdministratorCannotBeLocked;
        }

        // Seeded accounts have lockout disabled, and Identity refuses to change the lockout end date then.
        EnsureSucceeded(await userManager.SetLockoutEnabledAsync(user, true));

        if (isLocked)
        {
            EnsureSucceeded(await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue));
        }
        else
        {
            EnsureSucceeded(await userManager.SetLockoutEndDateAsync(user, null));
            EnsureSucceeded(await userManager.ResetAccessFailedCountAsync(user));
        }

        // Signs the user out of existing sessions at the next cookie validation.
        EnsureSucceeded(await userManager.UpdateSecurityStampAsync(user));
        return UserActionResult.Done;
    }

    private static string? NormalizeSearchTerm(string? searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return null;
        }

        string term = searchTerm.Trim();

        return term.Length > UserSearchTermMaxLength ? term[..UserSearchTermMaxLength] : term;
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            string errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"The identity operation failed: {errors}");
        }
    }
}