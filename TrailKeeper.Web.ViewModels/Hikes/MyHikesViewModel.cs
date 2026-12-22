namespace TrailKeeper.Web.ViewModels.Hikes;

public class MyHikesViewModel
{
    public int Year { get; set; }

    public HikeTotalsViewModel AllTime { get; set; } = new();

    public HikeTotalsViewModel ThisYear { get; set; } = new();

    public IReadOnlyList<MilestoneViewModel> Milestones { get; set; } = Array.Empty<MilestoneViewModel>();

    public IReadOnlyList<HikeListItemViewModel> Hikes { get; set; } = Array.Empty<HikeListItemViewModel>();
}