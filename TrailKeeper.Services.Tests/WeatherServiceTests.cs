using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using TrailKeeper.Data;
using TrailKeeper.Services.Core;
using TrailKeeper.Services.Core.Gpx;
using TrailKeeper.Services.Core.Weather;

namespace TrailKeeper.Services.Tests;

public class WeatherServiceTests
{
    // 10:00 in Sofia (UTC+2 in December).
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 8, 0, 0, TimeSpan.Zero);

    private static string Forecast(params object[] steps)
        => JsonSerializer.Serialize(new { type = "Feature", properties = new { timeseries = steps } });

    private static object Hourly(string timeUtc, double temperature, double windMs, double precipitation, string symbol = "cloudy") => new
    {
        time = timeUtc,
        data = new
        {
            instant = new { details = new { air_temperature = temperature, wind_speed = windMs } },
            next_1_hours = new { summary = new { symbol_code = symbol }, details = new { precipitation_amount = precipitation } },
            next_6_hours = new { summary = new { symbol_code = symbol }, details = new { precipitation_amount = precipitation * 6 } }
        }
    };

    private static object SixHourly(string timeUtc, double temperature, double windMs, double precipitation, string symbol = "cloudy") => new
    {
        time = timeUtc,
        data = new
        {
            instant = new { details = new { air_temperature = temperature, wind_speed = windMs } },
            next_6_hours = new { summary = new { symbol_code = symbol }, details = new { precipitation_amount = precipitation } }
        }
    };

    private static readonly string TwoDayForecast = Forecast(
        Hourly("2026-12-22T12:00:00Z", 20, 1, 9, "rain"),               // yesterday: ignored
        Hourly("2026-12-23T08:00:00Z", -1, 5, 0),                       // 10:00 local
        Hourly("2026-12-23T10:00:00Z", 2, 10, 0.4, "lightsnow"),        // 12:00 local
        Hourly("2026-12-23T12:00:00Z", 0, 4, 0.2),                      // 14:00 local
        SixHourly("2026-12-23T22:00:00Z", -5, 15, 2.0, "heavysnow"),    // 00:00 on the 24th, local
        SixHourly("2026-12-24T10:00:00Z", -2, 14, 1.0, "snowshowers_day"));

    private static async Task<(TrailKeeperDbContext Context, int TrailId)> CreateTrailWithRouteAsync()
    {
        var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);

        var trail = TestData.CreateTrail(1, 1);
        context.Trails.Add(trail);
        await context.SaveChangesAsync();

        using var stream = GpxSamples.ToStream(GpxSamples.ValidRoute());
        await new TrackService(context, new GpxParser()).SaveAsync(trail.Id, "route.gpx", stream);

        return (context, trail.Id);
    }

    private static WeatherService CreateService(TrailKeeperDbContext context, StubHttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://weather.test/") };

        return new WeatherService(
            httpClient,
            new TrackService(context, new GpxParser()),
            new MemoryCache(new MemoryCacheOptions()),
            new FixedTimeProvider(Now),
            NullLogger<WeatherService>.Instance);
    }

    [Fact]
    public async Task GetForecastAsync_SummarisesHourlyStepsIntoADay()
    {
        var (context, trailId) = await CreateTrailWithRouteAsync();
        using var db = context;

        var forecast = await CreateService(context, new StubHttpMessageHandler(HttpStatusCode.OK, TwoDayForecast))
            .GetForecastAsync(trailId);

        Assert.NotNull(forecast);
        Assert.Equal(1000, forecast!.ElevationM);

        var today = forecast.Days[0];
        Assert.Equal(new DateOnly(2026, 12, 23), today.Date);
        Assert.Equal(2, today.MaxTemperatureC);
        Assert.Equal(-1, today.MinTemperatureC);
        Assert.Equal(0.6, today.PrecipitationMm);
        Assert.Equal(2, today.PrecipitationHours);
        Assert.Equal(3, today.ForecastHours);
        Assert.Equal(36, today.MaxWindKmh);
        Assert.False(today.IsStrongWind);
        Assert.Equal("Light snow", today.Description);
    }

    [Fact]
    public async Task GetForecastAsync_UsesSixHourStepsAndLocalDates()
    {
        var (context, trailId) = await CreateTrailWithRouteAsync();
        using var db = context;

        var forecast = await CreateService(context, new StubHttpMessageHandler(HttpStatusCode.OK, TwoDayForecast))
            .GetForecastAsync(trailId);

        // 22:00 UTC on the 23rd is already the 24th in Sofia.
        var tomorrow = forecast!.Days[1];
        Assert.Equal(new DateOnly(2026, 12, 24), tomorrow.Date);
        Assert.Equal(-2, tomorrow.MaxTemperatureC);
        Assert.Equal(-5, tomorrow.MinTemperatureC);
        Assert.Equal(3.0, tomorrow.PrecipitationMm);
        Assert.Null(tomorrow.PrecipitationHours);
        Assert.Equal(54, tomorrow.MaxWindKmh);
        Assert.True(tomorrow.IsStrongWind);
        Assert.Equal("Snow showers", tomorrow.Description);
        Assert.Equal(2, forecast.Days.Count);
    }

    [Fact]
    public async Task GetForecastAsync_ReturnsAtMostFiveDays()
    {
        var (context, trailId) = await CreateTrailWithRouteAsync();
        using var db = context;
        var steps = Enumerable.Range(0, 8)
            .Select(day => SixHourly(Now.AddDays(day).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture), 1, 2, 0))
            .ToArray();

        var forecast = await CreateService(context, new StubHttpMessageHandler(HttpStatusCode.OK, Forecast(steps)))
            .GetForecastAsync(trailId);

        Assert.Equal(5, forecast!.Days.Count);
    }

    [Fact]
    public async Task GetForecastAsync_SendsInvariantCoordinatesAndAltitude()
    {
        var (context, trailId) = await CreateTrailWithRouteAsync();
        using var db = context;
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, TwoDayForecast);
        CultureInfo originalCulture = CultureInfo.CurrentCulture;

        try
        {
            // Bulgarian formatting uses a decimal comma; the request must not.
            CultureInfo.CurrentCulture = new CultureInfo("bg-BG");
            await CreateService(context, handler).GetForecastAsync(trailId);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }

        Uri request = Assert.Single(handler.Requests);
        Assert.Equal("/weatherapi/locationforecast/2.0/compact", request.AbsolutePath);
        Assert.Contains("lat=42.0000", request.Query);
        Assert.Contains("lon=23.0000", request.Query);
        Assert.Contains("altitude=1000", request.Query);
    }

    [Fact]
    public async Task GetForecastAsync_UsesTheCacheForRepeatedRequests()
    {
        var (context, trailId) = await CreateTrailWithRouteAsync();
        using var db = context;
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, TwoDayForecast);
        var service = CreateService(context, handler);

        await service.GetForecastAsync(trailId);
        await service.GetForecastAsync(trailId);

        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task GetForecastAsync_ReturnsNullWithoutARequestWhenTheTrailHasNoRoute()
    {
        using var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        var trail = TestData.CreateTrail(1, 1);
        context.Trails.Add(trail);
        await context.SaveChangesAsync();
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, TwoDayForecast);

        Assert.Null(await CreateService(context, handler).GetForecastAsync(trail.Id));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    [InlineData(HttpStatusCode.Forbidden, "{}")]
    [InlineData(HttpStatusCode.OK, "this is not json")]
    [InlineData(HttpStatusCode.OK, "{ \"properties\": { \"timeseries\": [] } }")]
    public async Task GetForecastAsync_ReturnsNullWhenTheServiceFails(HttpStatusCode statusCode, string content)
    {
        var (context, trailId) = await CreateTrailWithRouteAsync();
        using var db = context;

        Assert.Null(await CreateService(context, new StubHttpMessageHandler(statusCode, content)).GetForecastAsync(trailId));
    }

    [Fact]
    public async Task GetForecastAsync_RemembersAFailureForAShortTime()
    {
        var (context, trailId) = await CreateTrailWithRouteAsync();
        using var db = context;
        var handler = new StubHttpMessageHandler(HttpStatusCode.ServiceUnavailable, "{}");
        var service = CreateService(context, handler);

        await service.GetForecastAsync(trailId);
        await service.GetForecastAsync(trailId);

        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("clearsky_day", "Clear sky")]
    [InlineData("fair_night", "Mainly clear")]
    [InlineData("partlycloudy_day", "Partly cloudy")]
    [InlineData("cloudy", "Overcast")]
    [InlineData("fog", "Fog")]
    [InlineData("lightrain", "Light rain")]
    [InlineData("heavyrainshowers_day", "Heavy rain showers")]
    [InlineData("sleet", "Sleet")]
    [InlineData("lightsnowshowers_night", "Light snow showers")]
    [InlineData("heavysnow", "Heavy snow")]
    [InlineData("rainandthunder", "Thunderstorm")]
    [InlineData("somethingnew", "Unknown")]
    [InlineData(null, "Unknown")]
    public void MetSymbols_DescribeTheSymbolCode(string? code, string expected)
    {
        Assert.Equal(expected, MetSymbols.Describe(code).Description);
    }
}