namespace TrailKeeper.Web.ViewModels.Weather;

public class WeatherForecastViewModel
{
    public IReadOnlyList<WeatherDayViewModel> Days { get; set; } = Array.Empty<WeatherDayViewModel>();

    public int? ElevationM { get; set; }
}