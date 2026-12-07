using Microsoft.AspNetCore.Identity;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core;

namespace TrailKeeper.Services.Tests;

public class DashboardServiceTests
{
    [Fact]
    public async Task GetStatisticsAsync_ReturnsCountsOfAllEntities()
    {
        using var context = TestDbContextFactory.Create();
        context.Regions.AddRange(new Region { Id = 1, Name = "Rila" }, new Region { Id = 2, Name = "Pirin" });
        context.Difficulties.Add(new Difficulty { Id = 1, Name = "Easy", Level = 1 });
        context.Trails.Add(TestData.CreateTrail(1, 1));
        context.Users.Add(new IdentityUser { UserName = "user@example.com" });
        await context.SaveChangesAsync();
        var service = new DashboardService(context);

        var statistics = await service.GetStatisticsAsync();

        Assert.Equal(1, statistics.TrailsCount);
        Assert.Equal(2, statistics.RegionsCount);
        Assert.Equal(1, statistics.DifficultiesCount);
        Assert.Equal(1, statistics.UsersCount);
    }
}