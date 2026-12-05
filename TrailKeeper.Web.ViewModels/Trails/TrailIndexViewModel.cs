using TrailKeeper.Web.ViewModels.Shared;

namespace TrailKeeper.Web.ViewModels.Trails;

public class TrailIndexViewModel
{
    public TrailQueryViewModel Query { get; set; } = new();

    public PagedResult<TrailListItemViewModel> Trails { get; set; } = new();

    public IEnumerable<LookupItemViewModel> Regions { get; set; } = Array.Empty<LookupItemViewModel>();

    public IEnumerable<LookupItemViewModel> Difficulties { get; set; } = Array.Empty<LookupItemViewModel>();
}