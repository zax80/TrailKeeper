namespace TrailKeeper.Web.ViewModels.Admin;

public class UserListItemViewModel
{
    public string Id { get; set; } = null!;

    public string Email { get; set; } = null!;

    public bool IsAdministrator { get; set; }

    public bool IsLockedOut { get; set; }

    public int TrailsCount { get; set; }

    public int ReviewsCount { get; set; }

    public bool IsCurrentUser { get; set; }
}