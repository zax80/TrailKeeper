using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core;
using TrailKeeper.Web.ViewModels.Trails;

namespace TrailKeeper.Services.Tests;

public class TrailServiceTests
{
    private static TrailFormViewModel CreateForm(string name = "New trail") => new()
    {
        Name = name,
        Description = "A description that is long enough to be valid.",
        StartPoint = "Trailhead",
        LengthKm = 8.5m,
        ElevationGainM = 400,
        DurationHours = 3.5m,
        IsLoop = true,
        RegionId = 1,
        DifficultyId = 2
    };

    private static TrailKeeperDbContext CreateContext()
    {
        var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        return context;
    }

    [Fact]
    public async Task CreateAsync_SavesTheTrailWithItsCreator()
    {
        using var context = CreateContext();
        TestData.AddUser(context, "user-1", "hiker@example.com");
        var service = new TrailService(context);

        await service.CreateAsync(CreateForm(), "user-1");

        var trail = await context.Trails.SingleAsync();
        Assert.Equal("New trail", trail.Name);
        Assert.Equal(8.5m, trail.LengthKm);
        Assert.Equal(2, trail.DifficultyId);
        Assert.Equal("user-1", trail.CreatorId);
        Assert.True(trail.CreatedOn > DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task GetDetailsAsync_ReturnsNullForAMissingTrail()
    {
        using var context = CreateContext();
        var service = new TrailService(context);

        Assert.Null(await service.GetDetailsAsync(99));
    }

    [Fact]
    public async Task GetDetailsAsync_IncludesRegionDifficultyAndCreatorName()
    {
        using var context = CreateContext();
        TestData.AddUser(context, "user-1", "hiker@example.com");
        var trail = TestData.CreateTrail(2, 2, "Vihren");
        trail.CreatorId = "user-1";
        context.Trails.Add(trail);
        await context.SaveChangesAsync();
        var service = new TrailService(context);

        var details = await service.GetDetailsAsync(trail.Id);

        Assert.Equal("Vihren", details!.Name);
        Assert.Equal("Pirin", details.RegionName);
        Assert.Equal("Hard", details.DifficultyName);
        Assert.Equal("hiker@example.com", details.CreatorName);
        Assert.Equal(70, (int)Math.Round(details.EstimatedDurationHours * 60));
    }

    [Fact]
    public async Task GetDetailsAsync_UsesTheDefaultNameWhenTheTrailHasNoCreator()
    {
        using var context = CreateContext();
        var trail = TestData.CreateTrail(1, 1);
        context.Trails.Add(trail);
        await context.SaveChangesAsync();
        var service = new TrailService(context);

        var details = await service.GetDetailsAsync(trail.Id);

        Assert.Equal("Unknown", details!.CreatorName);
    }

    [Fact]
    public async Task GetForEditAsyncAndGetForDeleteAsync_ReturnDataOrNull()
    {
        using var context = CreateContext();
        var trail = TestData.CreateTrail(1, 1, "Musala");
        context.Trails.Add(trail);
        await context.SaveChangesAsync();
        var service = new TrailService(context);

        var edit = await service.GetForEditAsync(trail.Id);
        var delete = await service.GetForDeleteAsync(trail.Id);

        Assert.Equal("Musala", edit!.Name);
        Assert.Equal(1, edit.RegionId);
        Assert.Equal("Musala", delete!.Name);
        Assert.Equal("Rila", delete.RegionName);
        Assert.Null(await service.GetForEditAsync(99));
        Assert.Null(await service.GetForDeleteAsync(99));
    }

    [Fact]
    public async Task IsCreatorAsync_ReturnsTrueOnlyForTheCreator()
    {
        using var context = CreateContext();
        var trail = TestData.CreateTrail(1, 1);
        trail.CreatorId = "user-1";
        context.Trails.Add(trail);
        await context.SaveChangesAsync();
        var service = new TrailService(context);

        Assert.True(await service.IsCreatorAsync(trail.Id, "user-1"));
        Assert.False(await service.IsCreatorAsync(trail.Id, "user-2"));
        Assert.False(await service.IsCreatorAsync(99, "user-1"));
    }

    [Fact]
    public async Task UpdateAsync_ChangesTheTrail()
    {
        using var context = CreateContext();
        var trail = TestData.CreateTrail(1, 1, "Old name");
        context.Trails.Add(trail);
        await context.SaveChangesAsync();
        var service = new TrailService(context);

        bool updated = await service.UpdateAsync(trail.Id, CreateForm("Renamed"));

        Assert.True(updated);
        var saved = await context.Trails.SingleAsync();
        Assert.Equal("Renamed", saved.Name);
        Assert.Equal(2, saved.DifficultyId);
        Assert.Equal(8.5m, saved.LengthKm);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalseForAMissingTrail()
    {
        using var context = CreateContext();
        var service = new TrailService(context);

        Assert.False(await service.UpdateAsync(99, CreateForm()));
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheTrailOrReturnsFalse()
    {
        using var context = CreateContext();
        var trail = TestData.CreateTrail(1, 1);
        context.Trails.Add(trail);
        await context.SaveChangesAsync();
        var service = new TrailService(context);

        Assert.True(await service.DeleteAsync(trail.Id));
        Assert.False(await service.DeleteAsync(trail.Id));
        Assert.Empty(context.Trails);
    }

    [Fact]
    public async Task GetLatestAsync_ReturnsTheNewestTrailsFirst()
    {
        using var context = CreateContext();
        for (int day = 1; day <= 4; day++)
        {
            var trail = TestData.CreateTrail(1, 1, $"Trail {day}");
            trail.CreatedOn = new DateTime(2026, 11, day, 0, 0, 0, DateTimeKind.Utc);
            context.Trails.Add(trail);
        }

        await context.SaveChangesAsync();
        var service = new TrailService(context);

        var latest = await service.GetLatestAsync(2);

        Assert.Equal(new[] { "Trail 4", "Trail 3" }, latest.Select(t => t.Name));
    }

    // GetPagedAsync

    private static async Task AddSearchableTrailsAsync(TrailKeeperDbContext context)
    {
        var musala = TestData.CreateTrail(1, 1, "Musala Peak");
        musala.StartPoint = "Borovets";
        musala.LengthKm = 12m;
        musala.CreatedOn = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

        var vihren = TestData.CreateTrail(2, 2, "Vihren Peak");
        vihren.StartPoint = "Bansko";
        vihren.LengthKm = 9m;
        vihren.CreatedOn = new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc);

        context.Trails.AddRange(musala, vihren);
        await context.SaveChangesAsync();
    }

    [Theory]
    [InlineData("Borovets", "Musala Peak")]
    [InlineData("Pirin", "Vihren Peak")]
    [InlineData("Peak", "Musala Peak,Vihren Peak")]
    [InlineData("  Peak  ", "Musala Peak,Vihren Peak")]
    [InlineData("", "Musala Peak,Vihren Peak")]
    [InlineData("Nothing", "")]
    public async Task GetPagedAsync_SearchesNameStartPointAndRegion(string searchTerm, string expectedNames)
    {
        using var context = CreateContext();
        await AddSearchableTrailsAsync(context);
        var service = new TrailService(context);

        var result = await service.GetPagedAsync(new TrailQueryViewModel { SearchTerm = searchTerm });

        Assert.Equal(expectedNames, string.Join(",", result.Items.Select(t => t.Name)));
    }

    [Fact]
    public async Task GetPagedAsync_FiltersByRegionAndDifficulty()
    {
        using var context = CreateContext();
        await AddSearchableTrailsAsync(context);
        var service = new TrailService(context);

        var byRegion = await service.GetPagedAsync(new TrailQueryViewModel { RegionId = 2 });
        var byDifficulty = await service.GetPagedAsync(new TrailQueryViewModel { DifficultyId = 1 });
        var none = await service.GetPagedAsync(new TrailQueryViewModel { RegionId = 1, DifficultyId = 2 });

        Assert.Equal("Vihren Peak", Assert.Single(byRegion.Items).Name);
        Assert.Equal("Musala Peak", Assert.Single(byDifficulty.Items).Name);
        Assert.Empty(none.Items);
        Assert.Equal(0, none.TotalCount);
    }

    [Theory]
    [InlineData(TrailSorting.Name, "Musala Peak,Vihren Peak")]
    [InlineData(TrailSorting.Newest, "Vihren Peak,Musala Peak")]
    [InlineData(TrailSorting.ShortestFirst, "Vihren Peak,Musala Peak")]
    [InlineData(TrailSorting.LongestFirst, "Musala Peak,Vihren Peak")]
    [InlineData(TrailSorting.EasiestFirst, "Musala Peak,Vihren Peak")]
    public async Task GetPagedAsync_AppliesTheRequestedSorting(TrailSorting sorting, string expectedNames)
    {
        using var context = CreateContext();
        await AddSearchableTrailsAsync(context);
        var service = new TrailService(context);

        var result = await service.GetPagedAsync(new TrailQueryViewModel { Sorting = sorting });

        Assert.Equal(expectedNames, string.Join(",", result.Items.Select(t => t.Name)));
    }

    [Fact]
    public async Task GetPagedAsync_FallsBackToNameSortingForUnknownValues()
    {
        using var context = CreateContext();
        await AddSearchableTrailsAsync(context);
        var service = new TrailService(context);

        var result = await service.GetPagedAsync(new TrailQueryViewModel { Sorting = (TrailSorting)77 });

        Assert.Equal("Musala Peak", result.Items[0].Name);
    }

    [Fact]
    public async Task GetPagedAsync_SplitsResultsIntoPages()
    {
        using var context = CreateContext();
        for (int i = 1; i <= 20; i++)
        {
            context.Trails.Add(TestData.CreateTrail(1, 1, $"Trail {i:00}"));
        }

        await context.SaveChangesAsync();
        var service = new TrailService(context);

        var first = await service.GetPagedAsync(new TrailQueryViewModel { Page = 1 });
        var last = await service.GetPagedAsync(new TrailQueryViewModel { Page = 3 });

        Assert.Equal(20, first.TotalCount);
        Assert.Equal(3, first.TotalPages);
        Assert.Equal(first.PageSize, first.Items.Count);
        Assert.Equal("Trail 01", first.Items[0].Name);
        Assert.Equal(20 - 2 * first.PageSize, last.Items.Count);
        Assert.Equal("Trail 20", last.Items[^1].Name);
    }

    [Theory]
    [InlineData(999, 3)]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    public async Task GetPagedAsync_KeepsTheRequestedPageInsideTheValidRange(int requestedPage, int expectedPage)
    {
        using var context = CreateContext();
        for (int i = 1; i <= 20; i++)
        {
            context.Trails.Add(TestData.CreateTrail(1, 1, $"Trail {i:00}"));
        }

        await context.SaveChangesAsync();
        var service = new TrailService(context);

        var result = await service.GetPagedAsync(new TrailQueryViewModel { Page = requestedPage });

        Assert.Equal(expectedPage, result.Page);
        Assert.NotEmpty(result.Items);
    }

    [Fact]
    public async Task GetPagedAsync_ReturnsAnEmptyFirstPageWhenThereAreNoTrails()
    {
        using var context = CreateContext();
        var service = new TrailService(context);

        var result = await service.GetPagedAsync(new TrailQueryViewModel { Page = 4 });

        Assert.Empty(result.Items);
        Assert.Equal(1, result.Page);
        Assert.Equal(1, result.TotalPages);
    }

    private static void AddTrack(TrailKeeperDbContext context, int trailId, double latitude, double longitude)
    {
        context.TrailTracks.Add(new TrailTrack
        {
            TrailId = trailId,
            FileName = "route.gpx",
            PointsJson = "[]",
            StartLatitude = latitude,
            StartLongitude = longitude,
            UploadedOn = DateTime.UtcNow
        });
        context.SaveChanges();
    }

    [Fact]
    public async Task GetMapAsync_ReturnsMarkersOnlyForTrailsWithARoute()
    {
        using var context = CreateContext();
        await AddSearchableTrailsAsync(context);
        int musalaId = context.Trails.Single(t => t.Name == "Musala Peak").Id;
        AddTrack(context, musalaId, 42.18, 23.58);
        var service = new TrailService(context);

        var map = await service.GetMapAsync(new TrailQueryViewModel());

        var marker = Assert.Single(map.Markers);
        Assert.Equal("Musala Peak", marker.Name);
        Assert.Equal("Rila", marker.RegionName);
        Assert.Equal(1, marker.DifficultyLevel);
        Assert.Equal(42.18, marker.Latitude);
        Assert.Equal(1, map.TrailsWithoutRoute);
    }

    [Fact]
    public async Task GetMapAsync_AppliesTheSameFiltersAsTheList()
    {
        using var context = CreateContext();
        await AddSearchableTrailsAsync(context);
        foreach (var trail in context.Trails.ToList())
        {
            AddTrack(context, trail.Id, 42.0, 23.0);
        }

        var service = new TrailService(context);

        var byRegion = await service.GetMapAsync(new TrailQueryViewModel { RegionId = 2 });
        var bySearch = await service.GetMapAsync(new TrailQueryViewModel { SearchTerm = "Borovets" });

        Assert.Equal("Vihren Peak", Assert.Single(byRegion.Markers).Name);
        Assert.Equal("Musala Peak", Assert.Single(bySearch.Markers).Name);
        Assert.Equal(0, byRegion.TrailsWithoutRoute);
    }
}