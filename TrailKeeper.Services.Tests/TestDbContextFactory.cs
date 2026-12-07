using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;

namespace TrailKeeper.Services.Tests;

internal static class TestDbContextFactory
{
    public static TrailKeeperDbContext Create()
    {
        var options = new DbContextOptionsBuilder<TrailKeeperDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TrailKeeperDbContext(options);
    }
}