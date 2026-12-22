namespace TrailKeeper.Web.ViewModels.Hikes;

public class HikeButtonViewModel
{
    public int TrailId { get; set; }

    public bool IsAuthenticated { get; set; }

    public int TimesHiked { get; set; }

    public DateOnly? LastHikedOn { get; set; }

    public DateOnly Today { get; set; }
}