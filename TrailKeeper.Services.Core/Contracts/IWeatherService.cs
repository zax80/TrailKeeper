using TrailKeeper.Web.ViewModels.Weather;

namespace TrailKeeper.Services.Core.Contracts;

public interface IWeatherService
{
    /// <returns>The forecast for the start of the trail's route; null when the trail has no route
    /// or the weather service is unavailable.</returns>
    Task<WeatherForecastViewModel?> GetForecastAsync(int trailId);
}