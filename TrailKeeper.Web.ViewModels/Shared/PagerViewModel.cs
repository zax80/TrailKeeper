namespace TrailKeeper.Web.ViewModels.Shared;

public class PagerViewModel
{
    public int Page { get; set; }

    public int TotalPages { get; set; }

    public Dictionary<string, string> RouteValues { get; set; } = new();
}