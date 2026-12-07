using Microsoft.AspNetCore.Identity;
using TrailKeeper.Data;
using TrailKeeper.Data.Models;

namespace TrailKeeper.Services.Tests;

internal static class TestData
{
    public static Trail CreateTrail(int regionId, int difficultyId, string name = "Test trail")
    {
        return new Trail
        {
            Name = name,
            Description = "A description that is long enough to be valid.",
            StartPoint = "Trailhead",
            LengthKm = 5m,
            ElevationGainM = 100,
            DurationHours = 2m,
            CreatedOn = DateTime.UtcNow,
            RegionId = regionId,
            DifficultyId = difficultyId
        };
    }

    // Regions: 1 = Rila, 2 = Pirin. Difficulties: 1 = Easy (level 1), 2 = Hard (level 5).
    public static void SeedLookups(TrailKeeperDbContext context)
    {
        context.Regions.AddRange(
            new Region { Id = 1, Name = "Rila" },
            new Region { Id = 2, Name = "Pirin" });

        context.Difficulties.AddRange(
            new Difficulty { Id = 1, Name = "Easy", Level = 1 },
            new Difficulty { Id = 2, Name = "Hard", Level = 5 });

        context.SaveChanges();
    }

    public static IdentityUser AddUser(TrailKeeperDbContext context, string id, string userName)
    {
        var user = new IdentityUser { Id = id, UserName = userName };

        context.Users.Add(user);
        context.SaveChanges();

        return user;
    }
}