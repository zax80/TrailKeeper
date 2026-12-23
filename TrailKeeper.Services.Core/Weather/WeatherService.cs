using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Services.Core.Gpx;
using TrailKeeper.Web.ViewModels.Weather;

namespace TrailKeeper.Services.Core.Weather;

/// <summary>
/// Five-day forecast for the start of a route, from MET Norway's Locationforecast (CC BY 4.0).
/// </summary>
public class WeatherService : IWeatherService
{
    private const int ForecastDays = 5;
    private const double StrongWindKmh = 50;
    private const double WetHourThresholdMm = 0.1;
    private const int MiddayHour = 12;

    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);
    private static readonly TimeSpan FailureCacheDuration = TimeSpan.FromMinutes(5);

    // Days are cut at local midnight, so "Tuesday" means Tuesday for a hiker in Bulgaria.
    private static readonly TimeZoneInfo LocalZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sofia");

    private readonly HttpClient httpClient;
    private readonly ITrackService trackService;
    private readonly IMemoryCache cache;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<WeatherService> logger;

    public WeatherService(
        HttpClient httpClient,
        ITrackService trackService,
        IMemoryCache cache,
        TimeProvider timeProvider,
        ILogger<WeatherService> logger)
    {
        this.httpClient = httpClient;
        this.trackService = trackService;
        this.cache = cache;
        this.timeProvider = timeProvider;
        this.logger = logger;
    }

    public async Task<WeatherForecastViewModel?> GetForecastAsync(int trailId)
    {
        TrackPoint? start = await trackService.GetStartPointAsync(trailId);
        if (start == null)
        {
            return null;
        }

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
        // MET Norway asks for at most four decimals; more precision only defeats their caching.
        string url = string.Create(CultureInfo.InvariantCulture,
            $"weatherapi/locationforecast/2.0/compact?lat={start.Latitude:F4}&lon={start.Longitude:F4}");

        if (start.Elevation.HasValue)
        {
            // Without it the temperature is for the terrain model's height, which can be far below a hut.
            url += string.Create(CultureInfo.InvariantCulture, $"&altitude={Math.Round(start.Elevation.Value):F0}");
        }

        try
        {
            var response = await httpClient.GetFromJsonAsync<MetForecastResponse>(url);
            List<MetTimeStep>? steps = response?.Properties?.TimeSeries;

            return steps is { Count: > 0 } ? Map(steps, start.Elevation) : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException)
        {
            logger.LogWarning(ex, "Weather forecast could not be loaded for {Latitude}, {Longitude}.", start.Latitude, start.Longitude);
            return null;
        }
    }

    private WeatherForecastViewModel? Map(IEnumerable<MetTimeStep> steps, double? elevation)
    {
        DateOnly today = LocalDate(timeProvider.GetUtcNow());

        List<WeatherDayViewModel> days = steps
            .GroupBy(step => LocalDate(step.Time))
            .Where(day => day.Key >= today)
            .OrderBy(day => day.Key)
            .Select(day => MapDay(day.Key, day.ToList()))
            .OfType<WeatherDayViewModel>()
            .Take(ForecastDays)
            .ToList();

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

    private static WeatherDayViewModel? MapDay(DateOnly date, IReadOnlyList<MetTimeStep> steps)
    {
        List<double> temperatures = steps
            .Select(step => step.Data?.Instant?.Details?.AirTemperature)
            .OfType<double>()
            .ToList();

        if (temperatures.Count == 0)
        {
            return null;
        }

        double maxWindMs = steps
            .Select(step => step.Data?.Instant?.Details?.WindSpeed)
            .OfType<double>()
            .DefaultIfEmpty(0)
            .Max();

        double precipitation = 0;
        int hourlySteps = 0;
        int wetHours = 0;
        bool hasSixHourSteps = false;

        foreach (MetTimeStep step in steps)
        {
            // Near-term steps are hourly and also carry a 6-hour summary; using only the hourly value avoids counting twice.
            if (step.Data?.Next1Hours?.Details?.PrecipitationAmount is double hourly)
            {
                precipitation += hourly;
                hourlySteps++;

                if (hourly >= WetHourThresholdMm)
                {
                    wetHours++;
                }
            }
            else if (step.Data?.Next6Hours?.Details?.PrecipitationAmount is double sixHours)
            {
                precipitation += sixHours;
                hasSixHourSteps = true;
            }
        }

        var (description, icon) = MetSymbols.Describe(SymbolNearMidday(steps));
        double maxWindKmh = maxWindMs * 3.6;

        return new WeatherDayViewModel
        {
            Date = date,
            Description = description,
            Icon = icon,
            MaxTemperatureC = (int)Math.Round(temperatures.Max()),
            MinTemperatureC = (int)Math.Round(temperatures.Min()),
            PrecipitationMm = Math.Round(precipitation, 1),
            PrecipitationHours = hourlySteps > 0 && !hasSixHourSteps ? wetHours : null,
            ForecastHours = hourlySteps,
            MaxWindKmh = (int)Math.Round(maxWindKmh),
            IsStrongWind = maxWindKmh >= StrongWindKmh
        };
    }

    private static string? SymbolNearMidday(IEnumerable<MetTimeStep> steps)
    {
        return steps
            .Select(step => new
            {
                Hour = TimeZoneInfo.ConvertTime(step.Time, LocalZone).Hour,
                Symbol = step.Data?.Next6Hours?.Summary?.SymbolCode
                    ?? step.Data?.Next1Hours?.Summary?.SymbolCode
                    ?? step.Data?.Next12Hours?.Summary?.SymbolCode
            })
            .Where(candidate => candidate.Symbol != null)
            .OrderBy(candidate => Math.Abs(candidate.Hour - MiddayHour))
            .Select(candidate => candidate.Symbol)
            .FirstOrDefault();
    }

    private static DateOnly LocalDate(DateTimeOffset time)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, LocalZone).DateTime);
    }
}