namespace TrailKeeper.Web.ViewModels.Admin;

public class RegionListItemViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public int TrailsCount { get; set; }
}