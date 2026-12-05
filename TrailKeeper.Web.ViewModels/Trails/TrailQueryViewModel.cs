namespace TrailKeeper.Web.ViewModels.Trails;

public class TrailQueryViewModel
{
    public string? SearchTerm { get; set; }

    public int? RegionId { get; set; }

    public int? DifficultyId { get; set; }

    public TrailSorting Sorting { get; set; }

    public int Page { get; set; } = 1;

    // Route values for links that keep the current filters (for example the pager).
    public Dictionary<string, string> ToRouteValues()
    {
        var values = new Dictionary<string, string>();

        if (!string.IsNullOrWhiteSpace(SearchTerm))
        {
            values["searchTerm"] = SearchTerm.Trim();
        }

        if (RegionId.HasValue)
        {
            values["regionId"] = RegionId.Value.ToString();
        }

        if (DifficultyId.HasValue)
        {
            values["difficultyId"] = DifficultyId.Value.ToString();
        }

        if (Sorting != TrailSorting.Name)
        {
            values["sorting"] = ((int)Sorting).ToString();
        }

        return values;
    }
}