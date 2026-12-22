using TrailKeeper.Web.ViewModels.Shared;

namespace TrailKeeper.Web.ViewModels.Trails;

public class TrailMapViewModel
{
    public TrailQueryViewModel Query { get; set; } = new();

    public IReadOnlyList<TrailMapMarkerViewModel> Markers { get; set; } = Array.Empty<TrailMapMarkerViewModel>();

    public int TrailsWithoutRoute { get; set; }

    public IEnumerable<LookupItemViewModel> Regions { get; set; } = Array.Empty<LookupItemViewModel>();

    public IEnumerable<LookupItemViewModel> Difficulties { get; set; } = Array.Empty<LookupItemViewModel>();
}