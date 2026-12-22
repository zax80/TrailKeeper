using System.Globalization;
using System.Net;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using TrailKeeper.Data;
using TrailKeeper.Services.Core;
using TrailKeeper.Services.Core.Gpx;
using TrailKeeper.Services.Core.Weather;

namespace TrailKeeper.Services.Tests;

public class WeatherServiceTests
{
    private const string ForecastJson = """
        {
          "daily": {
            "time": ["2026-12-22", "2026-12-23"],
            "weather_code": [71, 0],
            "temperature_2m_max": [-2.4, 1.6],
            "temperature_2m_min": [-8.1, -6.0],
            "precipitation_sum": [4.26, 0.0],
            "precipitation_probability_max": [90, null],
            "wind_speed_10m_max": [62.3, 18.0]
          }
        }
        """;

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

    private static WeatherService CreateService(TrailKeeperDbContext context, StubHttpMessageHandler handler, IMemoryCache? cache = null)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://weather.test/") };

        return new WeatherService(
            httpClient,
            new TrackService(context, new GpxParser()),
            cache ?? new MemoryCache(new MemoryCacheOptions()),
            NullLogger<WeatherService>.Instance);
    }

    [Fact]
    public async Task GetForecastAsync_MapsTheDailyForecast()
    {
        var (context, trailId) = await CreateTrailWithRouteAsync();
        using var db = context;
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, ForecastJson);

        var forecast = await CreateService(context, handler).GetForecastAsync(trailId);

        Assert.NotNull(forecast);
        Assert.Equal(1000, forecast!.ElevationM);
        Assert.Equal(2, forecast.Days.Count);

        var snowy = forecast.Days[0];
        Assert.Equal(new DateOnly(2026, 12, 22), snowy.Date);
        Assert.Equal("Snow", snowy.Description);
        Assert.Equal(-2, snowy.MaxTemperatureC);
        Assert.Equal(-8, snowy.MinTemperatureC);
        Assert.Equal(4.3, snowy.PrecipitationMm);
        Assert.Equal(90, snowy.PrecipitationProbability);
        Assert.Equal(62, snowy.MaxWindKmh);
        Assert.True(snowy.IsStrongWind);

        var clear = forecast.Days[1];
        Assert.Equal("Clear sky", clear.Description);
        Assert.Null(clear.PrecipitationProbability);
        Assert.False(clear.IsStrongWind);
    }

    [Fact]
    public async Task GetForecastAsync_SendsInvariantCoordinatesAndElevation()
    {
        var (context, trailId) = await CreateTrailWithRouteAsync();
        using var db = context;
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, ForecastJson);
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

        string query = Assert.Single(handler.Requests).Query;
        Assert.Contains("latitude=42.0000", query);
        Assert.Contains("longitude=23.0000", query);
        Assert.Contains("elevation=1000", query);
        Assert.Contains("forecast_days=5", query);
    }

    [Fact]
    public async Task GetForecastAsync_UsesTheCacheForRepeatedRequests()
    {
        var (context, trailId) = await CreateTrailWithRouteAsync();
        using var db = context;
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, ForecastJson);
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
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, ForecastJson);

        Assert.Null(await CreateService(context, handler).GetForecastAsync(trail.Id));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    [InlineData(HttpStatusCode.OK, "this is not json")]
    [InlineData(HttpStatusCode.OK, "{ \"daily\": { \"time\": [] } }")]
    public async Task GetForecastAsync_ReturnsNullWhenTheServiceFails(HttpStatusCode statusCode, string content)
    {
        var (context, trailId) = await CreateTrailWithRouteAsync();
        using var db = context;
        var handler = new StubHttpMessageHandler(statusCode, content);

        Assert.Null(await CreateService(context, handler).GetForecastAsync(trailId));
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
    [InlineData(0, "Clear sky")]
    [InlineData(3, "Overcast")]
    [InlineData(45, "Fog")]
    [InlineData(63, "Rain")]
    [InlineData(75, "Snow")]
    [InlineData(95, "Thunderstorm")]
    [InlineData(99, "Thunderstorm with hail")]
    [InlineData(1234, "Unknown")]
    [InlineData(null, "Unknown")]
    public void WeatherCodes_DescribeTheWmoCode(int? code, string expected)
    {
        Assert.Equal(expected, WeatherCodes.Describe(code).Description);
    }
}