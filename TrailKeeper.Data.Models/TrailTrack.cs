namespace TrailKeeper.Data.Models;

public class TrailTrack
{
    public int Id { get; set; }

    public int TrailId { get; set; }

    public Trail Trail { get; set; } = null!;

    public double StartLatitude { get; set; }

    public double StartLongitude { get; set; }

    public double? StartElevation { get; set; }

    public string FileName { get; set; } = null!;

    // Compact JSON array of [latitude, longitude, elevation] triples.
    public string PointsJson { get; set; } = null!;

    public int PointsCount { get; set; }

    public decimal DistanceKm { get; set; }

    public int ElevationGainM { get; set; }

    public DateTime UploadedOn { get; set; }
}