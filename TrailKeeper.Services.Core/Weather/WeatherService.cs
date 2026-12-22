using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Services.Core.Gpx;
using TrailKeeper.Web.ViewModels.Weather;

namespace TrailKeeper.Services.Core.Weather;

public class WeatherService : IWeatherService
{
    private const int ForecastDays = 5;
    private const double StrongWindKmh = 50;
    private const string DailyVariables =
        "weather_code,temperature_2m_max,temperature_2m_min,precipitation_sum,precipitation_probability_max,wind_speed_10m_max";

    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);
    private static readonly TimeSpan FailureCacheDuration = TimeSpan.FromMinutes(5);

    private readonly HttpClient httpClient;
    private readonly ITrackService trackService;
    private readonly IMemoryCache cache;
    private readonly ILogger<WeatherService> logger;

    public WeatherService(HttpClient httpClient, ITrackService trackService, IMemoryCache cache, ILogger<WeatherService> logger)
    {
        this.httpClient = httpClient;
        this.trackService = trackService;
        this.cache = cache;
        this.logger = logger;
    }

    public async Task<WeatherForecastViewModel?> GetForecastAsync(int trailId)
    {
        TrackPoint? start = await trackService.GetStartPointAsync(trailId);
        if (start == null)
        {
            return null;
        }

        // Rounded coordinates: nearby trailheads share one cached forecast.
        string cacheKey = string.Create(CultureInfo.InvariantCulture,
            $"weather:{start.Latitude:F2}:{start.Longitude:F2}:{start.Elevation:F0}");

        if (cache.TryGetValue(cacheKey, out WeatherForecastViewModel? cached))
        {
            return cached;
        }

        WeatherForecastViewModel? forecast = await FetchAsync(start);

        // A failure is remembered briefly too, so an outage doesn't send a request on every page view.
        cache.Set(cacheKey, forecast, forecast != null ? CacheDuration : FailureCacheDuration);

        return forecast;
    }

    private async Task<WeatherForecastViewModel?> FetchAsync(TrackPoint start)
    {
        string url = string.Create(CultureInfo.InvariantCulture,
            $"v1/forecast?latitude={start.Latitude:F4}&longitude={start.Longitude:F4}&daily={DailyVariables}&timezone=auto&forecast_days={ForecastDays}");

        if (start.Elevation.HasValue)
        {
            // Without it the forecast uses the terrain model's height, which can be far below a mountain hut.
            url += string.Create(CultureInfo.InvariantCulture, $"&elevation={start.Elevation.Value:F0}");
        }

        try
        {
            var response = await httpClient.GetFromJsonAsync<OpenMeteoResponse>(url);

            return response?.Daily == null ? null : Map(response.Daily, start.Elevation);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException)
        {
            logger.LogWarning(ex, "Weather forecast could not be loaded for {Latitude}, {Longitude}.", start.Latitude, start.Longitude);
            return null;
        }
    }

    private static WeatherForecastViewModel? Map(OpenMeteoDaily daily, double? elevation)
    {
        var days = new List<WeatherDayViewModel>();

        for (int i = 0; i < daily.Time.Length; i++)
        {
            double? max = At(daily.TemperatureMax, i);
            double? min = At(daily.TemperatureMin, i);

            if (max == null || min == null ||
                !DateOnly.TryParseExact(daily.Time[i], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
            {
                continue;
            }

            var (description, icon) = WeatherCodes.Describe(At(daily.WeatherCode, i));
            double wind = At(daily.WindSpeedMax, i) ?? 0;
            double? probability = At(daily.PrecipitationProbabilityMax, i);

            days.Add(new WeatherDayViewModel
            {
                Date = date,
                Description = description,
                Icon = icon,
                MaxTemperatureC = (int)Math.Round(max.Value),
                MinTemperatureC = (int)Math.Round(min.Value),
                PrecipitationMm = Math.Round(At(daily.PrecipitationSum, i) ?? 0, 1),
                PrecipitationProbability = probability.HasValue ? (int)Math.Round(probability.Value) : null,
                MaxWindKmh = (int)Math.Round(wind),
                IsStrongWind = wind >= StrongWindKmh
            });
        }

        if (days.Count == 0)
        {
            return null;
        }

        return new WeatherForecastViewModel
        {
            Days = days,
            ElevationM = elevation.HasValue ? (int)Math.Round(elevation.Value) : null
        };
    }

    private static T? At<T>(T?[]? values, int index)
        where T : struct
    {
        return values != null && index < values.Length ? values[index] : null;
    }
}