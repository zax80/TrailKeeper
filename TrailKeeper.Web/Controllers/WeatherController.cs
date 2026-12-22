using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;

namespace TrailKeeper.Web.Controllers;

public class WeatherController : Controller
{
    private readonly IWeatherService weatherService;

    public WeatherController(IWeatherService weatherService)
    {
        this.weatherService = weatherService;
    }

    [HttpGet]
    public async Task<IActionResult> Forecast(int trailId)
    {
        var forecast = await weatherService.GetForecastAsync(trailId);

        if (forecast == null)
        {
            return NoContent();
        }

        return PartialView("_WeatherForecast", forecast);
    }
}