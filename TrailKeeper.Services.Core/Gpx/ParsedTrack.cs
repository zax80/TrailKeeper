namespace TrailKeeper.Services.Core.Gpx;

public class ParsedTrack
{
    public IReadOnlyList<TrackPoint> Points { get; init; } = Array.Empty<TrackPoint>();

    public decimal DistanceKm { get; init; }

    public int ElevationGainM { get; init; }
}