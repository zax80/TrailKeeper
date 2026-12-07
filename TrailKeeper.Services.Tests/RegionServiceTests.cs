using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Admin;

namespace TrailKeeper.Services.Tests;

public class RegionServiceTests
{
    [Fact]
    public async Task CreateAsync_TrimsValuesAndSavesRegion()
    {
        using var context = TestDbContextFactory.Create();
        var service = new RegionService(context);

        await service.CreateAsync(new RegionFormViewModel { Name = "  Rila  ", Description = " Highest range " });

        var region = await context.Regions.SingleAsync();
        Assert.Equal("Rila", region.Name);
        Assert.Equal("Highest range", region.Description);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsRegionsOrderedByNameWithTrailCounts()
    {
        using var context = TestDbContextFactory.Create();
        context.Regions.AddRange(new Region { Id = 1, Name = "Rila" }, new Region { Id = 2, Name = "Pirin" });
        context.Difficulties.Add(new Difficulty { Id = 1, Name = "Easy", Level = 1 });
        context.Trails.AddRange(TestData.CreateTrail(1, 1, "A"), TestData.CreateTrail(1, 1, "B"));
        await context.SaveChangesAsync();
        var service = new RegionService(context);

        var regions = (await service.GetAllAsync()).ToList();

        Assert.Equal(new[] { "Pirin", "Rila" }, regions.Select(r => r.Name));
        Assert.Equal(0, regions[0].TrailsCount);
        Assert.Equal(2, regions[1].TrailsCount);
    }

    [Fact]
    public async Task NameExistsAsync_ReturnsTrueForExistingName()
    {
        using var context = TestDbContextFactory.Create();
        context.Regions.Add(new Region { Id = 1, Name = "Rila" });
        await context.SaveChangesAsync();
        var service = new RegionService(context);

        Assert.True(await service.NameExistsAsync("Rila"));
        Assert.False(await service.NameExistsAsync("Pirin"));
    }

    [Fact]
    public async Task NameExistsAsync_IgnoresTheRegionBeingEdited()
    {
        using var context = TestDbContextFactory.Create();
        context.Regions.Add(new Region { Id = 1, Name = "Rila" });
        await context.SaveChangesAsync();
        var service = new RegionService(context);

        Assert.False(await service.NameExistsAsync("Rila", excludeId: 1));
    }

    [Fact]
    public async Task UpdateAsync_ChangesRegionAndReturnsTrue()
    {
        using var context = TestDbContextFactory.Create();
        context.Regions.Add(new Region { Id = 1, Name = "Rila" });
        await context.SaveChangesAsync();
        var service = new RegionService(context);

        bool updated = await service.UpdateAsync(1, new RegionFormViewModel { Name = "Rila Mountain" });

        Assert.True(updated);
        Assert.Equal("Rila Mountain", (await context.Regions.FindAsync(1))!.Name);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalseWhenRegionDoesNotExist()
    {
        using var context = TestDbContextFactory.Create();
        var service = new RegionService(context);

        bool updated = await service.UpdateAsync(99, new RegionFormViewModel { Name = "Nowhere" });

        Assert.False(updated);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsNotFoundForMissingRegion()
    {
        using var context = TestDbContextFactory.Create();
        var service = new RegionService(context);

        Assert.Equal(DeleteResult.NotFound, await service.DeleteAsync(99));
    }

    [Fact]
    public async Task DeleteAsync_ReturnsInUseAndKeepsRegionWhenTrailsExist()
    {
        using var context = TestDbContextFactory.Create();
        context.Regions.Add(new Region { Id = 1, Name = "Rila" });
        context.Difficulties.Add(new Difficulty { Id = 1, Name = "Easy", Level = 1 });
        context.Trails.Add(TestData.CreateTrail(1, 1));
        await context.SaveChangesAsync();
        var service = new RegionService(context);

        var result = await service.DeleteAsync(1);

        Assert.Equal(DeleteResult.InUse, result);
        Assert.Equal(1, await context.Regions.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_RemovesUnusedRegion()
    {
        using var context = TestDbContextFactory.Create();
        context.Regions.Add(new Region { Id = 1, Name = "Rila" });
        await context.SaveChangesAsync();
        var service = new RegionService(context);

        var result = await service.DeleteAsync(1);

        Assert.Equal(DeleteResult.Deleted, result);
        Assert.Equal(0, await context.Regions.CountAsync());
    }
}