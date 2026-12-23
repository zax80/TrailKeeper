using System;
namespace TrailKeeper.Web.ViewModels.Weather;

public class WeatherDayViewModel
{
    public DateOnly Date { get; set; }

    public string Description { get; set; } = null!;

    public string Icon { get; set; } = null!;

    public int MaxTemperatureC { get; set; }

    public int MinTemperatureC { get; set; }

    public double PrecipitationMm { get; set; }

    public int? PrecipitationHours { get; set; }

    public int ForecastHours { get; set; }

    public int MaxWindKmh { get; set; }

    public bool IsStrongWind { get; set; }
}
