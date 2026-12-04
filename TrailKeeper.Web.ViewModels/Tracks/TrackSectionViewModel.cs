namespace TrailKeeper.Web.ViewModels.Tracks;

public class TrackSectionViewModel
{
    public int TrailId { get; set; }

    public TrackInfoViewModel? Track { get; set; }

    public bool CanManage { get; set; }
}