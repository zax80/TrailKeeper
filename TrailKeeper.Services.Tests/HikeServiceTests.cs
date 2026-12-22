using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Hikes;

namespace TrailKeeper.Services.Tests;

public class HikeServiceTests
{
    private const string Alice = "user-1";
    private const string Bob = "user-2";

    private static readonly DateOnly Today = new(2026, 12, 22);

    private static (TrailKeeperDbContext Context, HikeService Service) CreateSut()
    {
        var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        TestData.AddUser(context, Alice, "alice@example.com");
        TestData.AddUser(context, Bob, "bob@example.com");

        var clock = new FixedTimeProvider(new DateTimeOffset(Today.ToDateTime(new TimeOnly(10, 0)), TimeSpan.Zero));

        return (context, new HikeService(context, clock));
    }

    private static int AddTrail(TrailKeeperDbContext context, int regionId = 1, decimal lengthKm = 5m, int ascentM = 100)
    {
        var trail = TestData.CreateTrail(regionId, 1);
        trail.LengthKm = lengthKm;
        trail.ElevationGainM = ascentM;
        context.Trails.Add(trail);
        context.SaveChanges();
        return trail.Id;
    }

    private static HikeFormViewModel On(DateOnly date) => new() { HikedOn = date };

    [Fact]
    public async Task LogAsync_SavesTheHike()
    {
        var (context, service) = CreateSut();
        using var db = context;
        int trailId = AddTrail(context);

        Assert.Equal(HikeLogResult.Logged, await service.LogAsync(trailId, Alice, On(Today)));

        var hike = await context.CompletedHikes.SingleAsync();
        Assert.Equal(Today, hike.HikedOn);
        Assert.Equal(Alice, hike.UserId);
    }

    [Fact]
    public async Task LogAsync_AllowsRepeatsOnOtherDaysButNotTheSameDay()
    {
        var (context, service) = CreateSut();
        using var db = context;
        int trailId = AddTrail(context);

        Assert.Equal(HikeLogResult.Logged, await service.LogAsync(trailId, Alice, On(Today)));
        Assert.Equal(HikeLogResult.AlreadyLogged, await service.LogAsync(trailId, Alice, On(Today)));
        Assert.Equal(HikeLogResult.Logged, await service.LogAsync(trailId, Alice, On(Today.AddDays(-30))));
        Assert.Equal(HikeLogResult.Logged, await service.LogAsync(trailId, Bob, On(Today)));
    }

    [Theory]
    [InlineData(1, HikeLogResult.Logged)]         // tomorrow in UTC is still today in Bulgaria late at night
    [InlineData(2, HikeLogResult.DateInFuture)]
    public async Task LogAsync_RejectsDatesInTheFuture(int daysAhead, HikeLogResult expected)
    {
        var (context, service) = CreateSut();
        using var db = context;
        int trailId = AddTrail(context);

        Assert.Equal(expected, await service.LogAsync(trailId, Alice, On(Today.AddDays(daysAhead))));
    }

    [Fact]
    public async Task LogAsync_RejectsVeryOldDatesAndMissingTrails()
    {
        var (context, service) = CreateSut();
        using var db = context;
        int trailId = AddTrail(context);

        Assert.Equal(HikeLogResult.DateTooOld, await service.LogAsync(trailId, Alice, On(new DateOnly(1900, 1, 1))));
        Assert.Equal(HikeLogResult.TrailNotFound, await service.LogAsync(999, Alice, On(Today)));
        Assert.Empty(context.CompletedHikes);
    }

    [Fact]
    public async Task GetButtonAsync_CountsTheUsersHikesOfTheTrail()
    {
        var (context, service) = CreateSut();
        using var db = context;
        int trailId = AddTrail(context);
        await service.LogAsync(trailId, Alice, On(Today.AddDays(-10)));
        await service.LogAsync(trailId, Alice, On(Today.AddDays(-2)));
        await service.LogAsync(trailId, Bob, On(Today));

        var button = await service.GetButtonAsync(trailId, Alice);

        Assert.Equal(2, button.TimesHiked);
        Assert.Equal(Today.AddDays(-2), button.LastHikedOn);
        Assert.Equal(Today, button.Today);
    }

    [Fact]
    public async Task GetButtonAsync_IsEmptyForAnonymousVisitors()
    {
        var (context, service) = CreateSut();
        using var db = context;
        int trailId = AddTrail(context);
        await service.LogAsync(trailId, Alice, On(Today));

        var button = await service.GetButtonAsync(trailId, null);

        Assert.False(button.IsAuthenticated);
        Assert.Equal(0, button.TimesHiked);
        Assert.Null(button.LastHikedOn);
    }

    [Fact]
    public async Task GetMyHikesAsync_CalculatesTotalsForAllTimeAndThisYear()
    {
        var (context, service) = CreateSut();
        using var db = context;
        int musala = AddTrail(context, regionId: 1, lengthKm: 12m, ascentM: 900);
        int vihren = AddTrail(context, regionId: 2, lengthKm: 8m, ascentM: 1000);
        await service.LogAsync(musala, Alice, On(Today));
        await service.LogAsync(musala, Alice, On(new DateOnly(2025, 8, 1)));
        await service.LogAsync(vihren, Alice, On(Today.AddDays(-5)));
        await service.LogAsync(vihren, Bob, On(Today));

        var result = await service.GetMyHikesAsync(Alice);

        Assert.Equal(2026, result.Year);
        Assert.Equal(3, result.AllTime.Hikes);
        Assert.Equal(2, result.AllTime.DistinctTrails);
        Assert.Equal(32m, result.AllTime.DistanceKm);
        Assert.Equal(2800, result.AllTime.AscentM);

        Assert.Equal(2, result.ThisYear.Hikes);
        Assert.Equal(20m, result.ThisYear.DistanceKm);

        Assert.Equal(new[] { Today, Today.AddDays(-5), new DateOnly(2025, 8, 1) }, result.Hikes.Select(h => h.HikedOn));
    }

    [Fact]
    public async Task GetMyHikesAsync_ReportsMilestones()
    {
        var (context, service) = CreateSut();
        using var db = context;
        int musala = AddTrail(context, regionId: 1, lengthKm: 60m, ascentM: 5000);
        int vihren = AddTrail(context, regionId: 2, lengthKm: 50m, ascentM: 4000);
        await service.LogAsync(musala, Alice, On(Today));
        await service.LogAsync(vihren, Alice, On(Today));

        var milestones = (await service.GetMyHikesAsync(Alice)).Milestones.ToDictionary(m => m.Title);

        Assert.True(milestones["First steps"].IsAchieved);
        Assert.False(milestones["Explorer"].IsAchieved);
        Assert.Equal("2 / 10 trails", milestones["Explorer"].Progress);
        Assert.True(milestones["Hundred kilometres"].IsAchieved);
        Assert.True(milestones["Everest"].IsAchieved);
        Assert.True(milestones["All regions"].IsAchieved);
    }

    [Fact]
    public async Task GetMyHikesAsync_IsEmptyForANewUser()
    {
        var (context, service) = CreateSut();
        using var db = context;

        var result = await service.GetMyHikesAsync(Alice);

        Assert.Empty(result.Hikes);
        Assert.Equal(0, result.AllTime.Hikes);
        Assert.All(result.Milestones, m => Assert.False(m.IsAchieved));
    }

    [Fact]
    public async Task DeleteAsync_RemovesOnlyTheUsersOwnHike()
    {
        var (context, service) = CreateSut();
        using var db = context;
        int trailId = AddTrail(context);
        await service.LogAsync(trailId, Alice, On(Today));
        int hikeId = (await context.CompletedHikes.SingleAsync()).Id;

        Assert.False(await service.DeleteAsync(hikeId, Bob));
        Assert.True(await service.DeleteAsync(hikeId, Alice));
        Assert.False(await service.DeleteAsync(hikeId, Alice));
        Assert.Empty(context.CompletedHikes);
    }
}