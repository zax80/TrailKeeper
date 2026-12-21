using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.GCommon;
using TrailKeeper.Services.Core;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Conditions;

namespace TrailKeeper.Services.Tests;

public class ConditionReportServiceTests
{
    private const string Alice = "user-1";
    private const string Bob = "user-2";

    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private static (TrailKeeperDbContext Context, FixedTimeProvider Clock, ConditionReportService Service, int TrailId) CreateSut()
    {
        var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        TestData.AddUser(context, Alice, "alice@example.com");
        TestData.AddUser(context, Bob, "bob@example.com");

        var trail = TestData.CreateTrail(1, 1);
        context.Trails.Add(trail);
        context.SaveChanges();

        var clock = new FixedTimeProvider(Start);

        return (context, clock, new ConditionReportService(context, clock), trail.Id);
    }

    private static ConditionReportFormViewModel Form(TrailCondition condition, string? note = null)
        => new() { Condition = condition, Note = note };

    [Fact]
    public async Task CreateAsync_SavesTheReportWithATrimmedNote()
    {
        var (context, _, service, trailId) = CreateSut();
        using var db = context;

        var result = await service.CreateAsync(trailId, Alice, Form(TrailCondition.Snow, "  Deep snow above the hut  "));

        Assert.Equal(ConditionReportResult.Created, result);
        var report = await context.TrailConditionReports.SingleAsync();
        Assert.Equal(TrailCondition.Snow, report.Condition);
        Assert.Equal("Deep snow above the hut", report.Note);
        Assert.Equal(Start.UtcDateTime, report.ReportedOn);
    }

    [Fact]
    public async Task CreateAsync_StoresAnEmptyNoteAsNull()
    {
        var (context, _, service, trailId) = CreateSut();
        using var db = context;

        await service.CreateAsync(trailId, Alice, Form(TrailCondition.AllClear, "   "));

        Assert.Null((await context.TrailConditionReports.SingleAsync()).Note);
    }

    [Fact]
    public async Task CreateAsync_ReturnsTrailNotFoundForAMissingTrail()
    {
        var (context, _, service, _) = CreateSut();
        using var db = context;

        Assert.Equal(ConditionReportResult.TrailNotFound, await service.CreateAsync(999, Alice, Form(TrailCondition.Mud)));
        Assert.Empty(context.TrailConditionReports);
    }

    [Fact]
    public async Task CreateAsync_AllowsOneReportPerUserAndTrailEvery24Hours()
    {
        var (context, clock, service, trailId) = CreateSut();
        using var db = context;

        Assert.Equal(ConditionReportResult.Created, await service.CreateAsync(trailId, Alice, Form(TrailCondition.Snow)));

        clock.Advance(TimeSpan.FromHours(23));
        Assert.Equal(ConditionReportResult.TooSoon, await service.CreateAsync(trailId, Alice, Form(TrailCondition.Ice)));
        Assert.Equal(ConditionReportResult.Created, await service.CreateAsync(trailId, Bob, Form(TrailCondition.Ice)));

        clock.Advance(TimeSpan.FromHours(2));
        Assert.Equal(ConditionReportResult.Created, await service.CreateAsync(trailId, Alice, Form(TrailCondition.Mud)));
    }

    [Fact]
    public async Task GetSectionAsync_ShowsRecentReportsNewestFirstWithTheirAge()
    {
        var (context, clock, service, trailId) = CreateSut();
        using var db = context;
        await service.CreateAsync(trailId, Alice, Form(TrailCondition.Snow));
        clock.Advance(TimeSpan.FromDays(3));
        await service.CreateAsync(trailId, Bob, Form(TrailCondition.Mud));

        var section = await service.GetSectionAsync(trailId, null, false);

        Assert.Equal(new[] { TrailCondition.Mud, TrailCondition.Snow }, section.Reports.Select(r => r.Condition));
        Assert.Equal(new[] { 0, 3 }, section.Reports.Select(r => r.DaysAgo));
        Assert.Equal("bob", section.Reports[0].AuthorName);
    }

    [Fact]
    public async Task GetSectionAsync_HidesReportsOlderThanTheirLifetime()
    {
        var (context, clock, service, trailId) = CreateSut();
        using var db = context;
        await service.CreateAsync(trailId, Alice, Form(TrailCondition.Snow));

        clock.Advance(TimeSpan.FromDays(ApplicationConstants.ConditionReportLifetimeDays + 1));
        var section = await service.GetSectionAsync(trailId, Alice, false);

        Assert.Empty(section.Reports);
        Assert.Equal(1, await context.TrailConditionReports.CountAsync());
    }

    [Fact]
    public async Task GetSectionAsync_ReportsWhetherTheUserCanReportAgain()
    {
        var (context, _, service, trailId) = CreateSut();
        using var db = context;
        await service.CreateAsync(trailId, Alice, Form(TrailCondition.Snow));

        Assert.False((await service.GetSectionAsync(trailId, Alice, false)).CanReport);
        Assert.True((await service.GetSectionAsync(trailId, Bob, false)).CanReport);

        var anonymous = await service.GetSectionAsync(trailId, null, false);
        Assert.False(anonymous.CanReport);
        Assert.False(anonymous.IsAuthenticated);
    }

    [Fact]
    public async Task GetSectionAsync_LetsAuthorsAndAdministratorsDelete()
    {
        var (context, _, service, trailId) = CreateSut();
        using var db = context;
        await service.CreateAsync(trailId, Alice, Form(TrailCondition.Snow));

        Assert.True((await service.GetSectionAsync(trailId, Alice, false)).Reports.Single().CanDelete);
        Assert.False((await service.GetSectionAsync(trailId, Bob, false)).Reports.Single().CanDelete);
        Assert.True((await service.GetSectionAsync(trailId, "admin", true)).Reports.Single().CanDelete);
    }

    [Fact]
    public async Task DeleteAsync_FollowsTheOwnershipRules()
    {
        var (context, _, service, trailId) = CreateSut();
        using var db = context;
        await service.CreateAsync(trailId, Alice, Form(TrailCondition.Snow));
        int reportId = (await context.TrailConditionReports.SingleAsync()).Id;

        Assert.Null(await service.DeleteAsync(reportId, Bob, false));
        Assert.Equal(trailId, await service.DeleteAsync(reportId, "admin", true));
        Assert.Null(await service.DeleteAsync(reportId, Alice, false));
        Assert.Empty(context.TrailConditionReports);
    }

    [Theory]
    [InlineData(TrailCondition.Other, null, false)]
    [InlineData(TrailCondition.Other, "   ", false)]
    [InlineData(TrailCondition.Other, "Bridge washed away", true)]
    [InlineData(TrailCondition.Snow, null, true)]
    public void Form_RequiresANoteOnlyForOther(TrailCondition condition, string? note, bool isValid)
    {
        var model = Form(condition, note);
        var results = new List<ValidationResult>();

        bool valid = Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);

        Assert.Equal(isValid, valid);
    }
}