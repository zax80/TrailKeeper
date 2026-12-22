namespace TrailKeeper.Web.ViewModels.Trails;

public class TrailMapMarkerViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string RegionName { get; set; } = null!;

    public string DifficultyName { get; set; } = null!;

    public int DifficultyLevel { get; set; }

    public decimal LengthKm { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }
}