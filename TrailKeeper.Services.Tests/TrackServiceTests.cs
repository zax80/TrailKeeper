using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Services.Core;
using TrailKeeper.Services.Core.Gpx;
using static TrailKeeper.GCommon.ValidationConstants;

namespace TrailKeeper.Services.Tests;

public class TrackServiceTests
{
    private static async Task<(TrailKeeperDbContext Context, TrackService Service, int TrailId)> CreateSutAsync()
    {
        var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);

        var trail = TestData.CreateTrail(1, 1);
        context.Trails.Add(trail);
        await context.SaveChangesAsync();

        return (context, new TrackService(context, new GpxParser()), trail.Id);
    }

    [Fact]
    public async Task SaveAsync_ReturnsFalseWhenTheTrailDoesNotExist()
    {
        var (context, service, _) = await CreateSutAsync();
        using var _ = context;
        using var stream = GpxSamples.ToStream(GpxSamples.ValidRoute());

        bool saved = await service.SaveAsync(999, "route.gpx", stream);

        Assert.False(saved);
        Assert.Empty(context.TrailTracks);
    }

    [Fact]
    public async Task SaveAsync_StoresStatisticsAndCompactPoints()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var _ = context;
        using var stream = GpxSamples.ToStream(GpxSamples.ValidRoute());

        bool saved = await service.SaveAsync(trailId, "route.gpx", stream);

        Assert.True(saved);

        var track = await context.TrailTracks.SingleAsync();
        Assert.Equal("route.gpx", track.FileName);
        Assert.Equal(3, track.PointsCount);
        Assert.Equal(30, track.ElevationGainM);
        Assert.InRange(track.DistanceKm, 2.20m, 2.25m);

        var points = JsonSerializer.Deserialize<double?[][]>(track.PointsJson)!;
        Assert.Equal(3, points.Length);
        Assert.Equal(new double?[] { 42.0, 23.0, 1000.0 }, points[0]);
    }

    [Fact]
    public async Task SaveAsync_ReplacesTheExistingTrackOfTheTrail()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var _ = context;

        using (var first = GpxSamples.ToStream(GpxSamples.ValidRoute()))
        {
            await service.SaveAsync(trailId, "first.gpx", first);
        }

        string longer = GpxSamples.Create((42.0, 23.0, 1000), (42.1, 23.0, 1100), (42.2, 23.0, 1200), (42.3, 23.0, 1300));
        using (var second = GpxSamples.ToStream(longer))
        {
            await service.SaveAsync(trailId, "second.gpx", second);
        }

        var track = await context.TrailTracks.SingleAsync();
        Assert.Equal("second.gpx", track.FileName);
        Assert.Equal(4, track.PointsCount);
    }

    [Fact]
    public async Task SaveAsync_CutsVeryLongFileNames()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var _ = context;
        using var stream = GpxSamples.ToStream(GpxSamples.ValidRoute());

        await service.SaveAsync(trailId, new string('a', 400) + ".gpx", stream);

        var track = await context.TrailTracks.SingleAsync();
        Assert.Equal(TrackFileNameMaxLength, track.FileName.Length);
    }

    [Fact]
    public async Task SaveAsync_FallsBackToADefaultNameWhenTheNameIsEmpty()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var _ = context;
        using var stream = GpxSamples.ToStream(GpxSamples.ValidRoute());

        await service.SaveAsync(trailId, "   ", stream);

        Assert.Equal("track.gpx", (await context.TrailTracks.SingleAsync()).FileName);
    }

    [Fact]
    public async Task SaveAsync_ThrowsAndStoresNothingForInvalidGpx()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var _ = context;
        using var stream = GpxSamples.ToStream("definitely not gpx");

        await Assert.ThrowsAsync<InvalidGpxException>(() => service.SaveAsync(trailId, "bad.gpx", stream));

        Assert.Empty(context.TrailTracks);
    }

    [Fact]
    public async Task GetInfoAsyncAndGetPointsJsonAsync_ReturnNullWhenThereIsNoTrack()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var _ = context;

        Assert.Null(await service.GetInfoAsync(trailId));
        Assert.Null(await service.GetPointsJsonAsync(trailId));
    }

    [Fact]
    public async Task GetInfoAsyncAndGetPointsJsonAsync_ReturnTheStoredTrack()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var _ = context;
        using var stream = GpxSamples.ToStream(GpxSamples.ValidRoute());
        await service.SaveAsync(trailId, "route.gpx", stream);

        var info = await service.GetInfoAsync(trailId);
        string? json = await service.GetPointsJsonAsync(trailId);

        Assert.Equal("route.gpx", info!.FileName);
        Assert.Equal(3, info.PointsCount);
        Assert.StartsWith("[[", json);
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheTrackOrReturnsFalse()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var _ = context;
        using var stream = GpxSamples.ToStream(GpxSamples.ValidRoute());
        await service.SaveAsync(trailId, "route.gpx", stream);

        Assert.True(await service.DeleteAsync(trailId));
        Assert.False(await service.DeleteAsync(trailId));
        Assert.Empty(context.TrailTracks);
    }

    [Fact]
    public async Task GetStartPointAsync_ReturnsTheFirstPointWithElevation()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;
        using var stream = GpxSamples.ToStream(GpxSamples.ValidRoute());
        await service.SaveAsync(trailId, "route.gpx", stream);

        var start = await service.GetStartPointAsync(trailId);

        Assert.NotNull(start);
        Assert.Equal(42.0, start!.Latitude, 6);
        Assert.Equal(23.0, start.Longitude, 6);
        Assert.Equal(1000.0, start.Elevation);
    }

    [Fact]
    public async Task GetStartPointAsync_ReturnsNullWhenThereIsNoTrack()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;

        Assert.Null(await service.GetStartPointAsync(trailId));
    }

    [Fact]
    public async Task GetGpxFileAsync_ReturnsAFileThatParsesBackToTheSameRoute()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;
        using (var upload = GpxSamples.ToStream(GpxSamples.ValidRoute()))
        {
            await service.SaveAsync(trailId, "route.gpx", upload);
        }

        var file = await service.GetGpxFileAsync(trailId);

        Assert.NotNull(file);
        Assert.Equal("route.gpx", file!.FileName);

        using var downloaded = new MemoryStream(file.Content);
        var parsed = new GpxParser().Parse(downloaded);

        Assert.Equal(3, parsed.Points.Count);
        Assert.Equal(42.0, parsed.Points[0].Latitude, 6);
        Assert.Equal(1000.0, parsed.Points[0].Elevation);
        Assert.Equal(30, parsed.ElevationGainM);
    }

    [Fact]
    public async Task GetGpxFileAsync_ReturnsNullWhenThereIsNoTrack()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;

        Assert.Null(await service.GetGpxFileAsync(trailId));
    }

    [Fact]
    public async Task SaveAsync_StoresTheStartPoint()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;
        using var stream = GpxSamples.ToStream(GpxSamples.ValidRoute());

        await service.SaveAsync(trailId, "route.gpx", stream);

        var track = await context.TrailTracks.SingleAsync();
        Assert.Equal(42.0, track.StartLatitude, 6);
        Assert.Equal(23.0, track.StartLongitude, 6);
        Assert.Equal(1000.0, track.StartElevation);
    }
}