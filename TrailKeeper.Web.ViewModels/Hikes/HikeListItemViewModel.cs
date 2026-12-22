namespace TrailKeeper.Web.ViewModels.Hikes;

public class HikeListItemViewModel
{
    public int Id { get; set; }

    public int TrailId { get; set; }

    public string TrailName { get; set; } = null!;

    public string RegionName { get; set; } = null!;

    public DateOnly HikedOn { get; set; }

    public decimal LengthKm { get; set; }

    public int ElevationGainM { get; set; }
}