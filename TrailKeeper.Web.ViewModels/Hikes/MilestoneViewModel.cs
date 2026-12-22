namespace TrailKeeper.Web.ViewModels.Hikes;

public class MilestoneViewModel
{
    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public bool IsAchieved { get; set; }

    public string Progress { get; set; } = null!;
}