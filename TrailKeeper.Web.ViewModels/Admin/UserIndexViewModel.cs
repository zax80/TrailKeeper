using TrailKeeper.Web.ViewModels.Shared;

namespace TrailKeeper.Web.ViewModels.Admin;

public class UserIndexViewModel
{
    public string? SearchTerm { get; set; }

    public PagedResult<UserListItemViewModel> Users { get; set; } = new();
}