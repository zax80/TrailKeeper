using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core;
using TrailKeeper.Services.Core.Contracts;

namespace TrailKeeper.Services.Tests;

public class FavoriteServiceTests
{
    private const string Alice = "user-1";
    private const string Bob = "user-2";

    private static TrailKeeperDbContext CreateContext()
    {
        var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        TestData.AddUser(context, Alice, "alice@example.com");
        TestData.AddUser(context, Bob, "bob@example.com");
        return context;
    }

    private static int AddTrail(TrailKeeperDbContext context, string name = "Test trail")
    {
        var trail = TestData.CreateTrail(1, 1, name);
        context.Trails.Add(trail);
        context.SaveChanges();
        return trail.Id;
    }

    [Fact]
    public async Task ToggleAsync_AddsAndThenRemovesTheFavorite()
    {
        using var context = CreateContext();
        int trailId = AddTrail(context);
        var service = new FavoriteService(context);

        Assert.Equal(ToggleFavoriteResult.Added, await service.ToggleAsync(trailId, Alice));
        Assert.Equal(1, await context.Favorites.CountAsync());

        Assert.Equal(ToggleFavoriteResult.Removed, await service.ToggleAsync(trailId, Alice));
        Assert.Empty(context.Favorites);
    }

    [Fact]
    public async Task ToggleAsync_ReturnsTrailNotFoundForAMissingTrail()
    {
        using var context = CreateContext();
        var service = new FavoriteService(context);

        Assert.Equal(ToggleFavoriteResult.TrailNotFound, await service.ToggleAsync(999, Alice));
        Assert.Empty(context.Favorites);
    }

    [Fact]
    public async Task ToggleAsync_KeepsFavoritesOfDifferentUsersSeparate()
    {
        using var context = CreateContext();
        int trailId = AddTrail(context);
        var service = new FavoriteService(context);

        await service.ToggleAsync(trailId, Alice);
        await service.ToggleAsync(trailId, Bob);
        await service.ToggleAsync(trailId, Alice);

        var favorite = await context.Favorites.SingleAsync();
        Assert.Equal(Bob, favorite.UserId);
    }

    [Fact]
    public async Task GetButtonAsync_ReturnsCountAndStateForTheCurrentUser()
    {
        using var context = CreateContext();
        int trailId = AddTrail(context);
        context.Favorites.AddRange(
            new Favorite { UserId = Alice, TrailId = trailId, CreatedOn = DateTime.UtcNow },
            new Favorite { UserId = Bob, TrailId = trailId, CreatedOn = DateTime.UtcNow });
        await context.SaveChangesAsync();
        var service = new FavoriteService(context);

        var asAlice = await service.GetButtonAsync(trailId, Alice);

        Assert.Equal(2, asAlice.FavoritesCount);
        Assert.True(asAlice.IsAuthenticated);
        Assert.True(asAlice.IsFavorite);
    }

    [Fact]
    public async Task GetButtonAsync_IsNeverFavoriteForAnonymousVisitors()
    {
        using var context = CreateContext();
        int trailId = AddTrail(context);
        context.Favorites.Add(new Favorite { UserId = Alice, TrailId = trailId, CreatedOn = DateTime.UtcNow });
        await context.SaveChangesAsync();
        var service = new FavoriteService(context);

        var anonymous = await service.GetButtonAsync(trailId, null);

        Assert.Equal(1, anonymous.FavoritesCount);
        Assert.False(anonymous.IsAuthenticated);
        Assert.False(anonymous.IsFavorite);
    }

    [Fact]
    public async Task GetFavoritesAsync_ReturnsOnlyTheUsersTrailsNewestFirst()
    {
        using var context = CreateContext();
        int musala = AddTrail(context, "Musala");
        int vihren = AddTrail(context, "Vihren");
        int botev = AddTrail(context, "Botev");
        context.Favorites.AddRange(
            new Favorite { UserId = Alice, TrailId = musala, CreatedOn = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc) },
            new Favorite { UserId = Alice, TrailId = vihren, CreatedOn = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc) },
            new Favorite { UserId = Bob, TrailId = botev, CreatedOn = DateTime.UtcNow });
        await context.SaveChangesAsync();
        var service = new FavoriteService(context);

        var favorites = await service.GetFavoritesAsync(Alice);

        Assert.Equal(new[] { "Vihren", "Musala" }, favorites.Select(t => t.Name));
    }

    [Fact]
    public async Task GetFavoritesAsync_ReturnsAnEmptyListForAUserWithoutFavorites()
    {
        using var context = CreateContext();
        AddTrail(context);
        var service = new FavoriteService(context);

        Assert.Empty(await service.GetFavoritesAsync(Bob));
    }
}