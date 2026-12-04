namespace TrailKeeper.Web.ViewModels.Tracks;

public class TrackInfoViewModel
{
    public string FileName { get; set; } = null!;

    public decimal DistanceKm { get; set; }

    public int ElevationGainM { get; set; }

    public int PointsCount { get; set; }

    public DateTime UploadedOn { get; set; }
}