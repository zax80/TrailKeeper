using TrailKeeper.Services.Core;

namespace TrailKeeper.Services.Tests;

public class LookupServiceTests
{
    [Fact]
    public async Task GetRegionsAsync_ReturnsRegionsOrderedByName()
    {
        using var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        var service = new LookupService(context);

        var regions = await service.GetRegionsAsync();

        Assert.Equal(new[] { "Pirin", "Rila" }, regions.Select(r => r.Name));
    }

    [Fact]
    public async Task GetDifficultiesAsync_ReturnsDifficultiesOrderedByLevel()
    {
        using var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        var service = new LookupService(context);

        var difficulties = await service.GetDifficultiesAsync();

        Assert.Equal(new[] { "Easy", "Hard" }, difficulties.Select(d => d.Name));
    }

    [Fact]
    public async Task ExistsMethods_ReportWhetherTheRecordExists()
    {
        using var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        var service = new LookupService(context);

        Assert.True(await service.RegionExistsAsync(1));
        Assert.False(await service.RegionExistsAsync(99));
        Assert.True(await service.DifficultyExistsAsync(2));
        Assert.False(await service.DifficultyExistsAsync(99));
    }
}