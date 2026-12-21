namespace TrailKeeper.Web.ViewModels.Shared;

public class PagerViewModel
{
    public int Page { get; set; }

    public int TotalPages { get; set; }

    public string Area { get; set; } = string.Empty;

    public string Controller { get; set; } = "Trails";

    public string Action { get; set; } = "Index";

    public Dictionary<string, string> RouteValues { get; set; } = new();
}