using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Admin;

namespace TrailKeeper.Services.Tests;

public class DifficultyServiceTests
{
    [Fact]
    public async Task CreateAsync_TrimsNameAndSavesLevel()
    {
        using var context = TestDbContextFactory.Create();
        var service = new DifficultyService(context);

        await service.CreateAsync(new DifficultyFormViewModel { Name = "  Moderate ", Level = 3 });

        var difficulty = await context.Difficulties.SingleAsync();
        Assert.Equal("Moderate", difficulty.Name);
        Assert.Equal(3, difficulty.Level);
    }

    [Fact]
    public async Task GetAllAsync_OrdersByLevelAndCountsTrails()
    {
        using var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        context.Trails.Add(TestData.CreateTrail(1, 1));
        await context.SaveChangesAsync();
        var service = new DifficultyService(context);

        var difficulties = (await service.GetAllAsync()).ToList();

        Assert.Equal(new[] { "Easy", "Hard" }, difficulties.Select(d => d.Name));
        Assert.Equal(new[] { 1, 0 }, difficulties.Select(d => d.TrailsCount));
    }

    [Fact]
    public async Task GetForEditAsync_ReturnsValuesOrNull()
    {
        using var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        var service = new DifficultyService(context);

        var model = await service.GetForEditAsync(2);

        Assert.NotNull(model);
        Assert.Equal("Hard", model!.Name);
        Assert.Null(await service.GetForEditAsync(99));
    }

    [Fact]
    public async Task GetForDeleteAsync_ReturnsTrailCount()
    {
        using var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        context.Trails.AddRange(TestData.CreateTrail(1, 2, "A"), TestData.CreateTrail(1, 2, "B"));
        await context.SaveChangesAsync();
        var service = new DifficultyService(context);

        var model = await service.GetForDeleteAsync(2);

        Assert.Equal(2, model!.TrailsCount);
        Assert.Null(await service.GetForDeleteAsync(99));
    }

    [Fact]
    public async Task NameExistsAsync_RespectsTheExcludedId()
    {
        using var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        var service = new DifficultyService(context);

        Assert.True(await service.NameExistsAsync("Easy"));
        Assert.False(await service.NameExistsAsync("Easy", excludeId: 1));
        Assert.False(await service.NameExistsAsync("Missing"));
    }

    [Fact]
    public async Task UpdateAsync_ChangesDifficultyOrReturnsFalse()
    {
        using var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        var service = new DifficultyService(context);

        bool updated = await service.UpdateAsync(1, new DifficultyFormViewModel { Name = "Very easy", Level = 2 });

        Assert.True(updated);
        var difficulty = await context.Difficulties.FindAsync(1);
        Assert.Equal("Very easy", difficulty!.Name);
        Assert.Equal(2, difficulty.Level);
        Assert.False(await service.UpdateAsync(99, new DifficultyFormViewModel { Name = "None", Level = 1 }));
    }

    [Fact]
    public async Task DeleteAsync_ReturnsTheCorrectResultForEachState()
    {
        using var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        context.Trails.Add(TestData.CreateTrail(1, 1));
        await context.SaveChangesAsync();
        var service = new DifficultyService(context);

        Assert.Equal(DeleteResult.NotFound, await service.DeleteAsync(99));
        Assert.Equal(DeleteResult.InUse, await service.DeleteAsync(1));
        Assert.Equal(DeleteResult.Deleted, await service.DeleteAsync(2));
        Assert.Equal(1, await context.Difficulties.CountAsync());
    }
}