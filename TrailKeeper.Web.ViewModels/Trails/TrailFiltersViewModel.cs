using TrailKeeper.Web.ViewModels.Shared;

namespace TrailKeeper.Web.ViewModels.Trails;

public class TrailFiltersViewModel
{
    public TrailQueryViewModel Query { get; set; } = new();

    public IEnumerable<LookupItemViewModel> Regions { get; set; } = Array.Empty<LookupItemViewModel>();

    public IEnumerable<LookupItemViewModel> Difficulties { get; set; } = Array.Empty<LookupItemViewModel>();

    public string Action { get; set; } = "Index";

    public bool ShowSorting { get; set; } = true;

    public bool IsFiltered =>
        !string.IsNullOrWhiteSpace(Query.SearchTerm) || Query.RegionId.HasValue || Query.DifficultyId.HasValue;
}
