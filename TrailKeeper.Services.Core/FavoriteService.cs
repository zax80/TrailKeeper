using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Favorites;
using TrailKeeper.Web.ViewModels.Trails;

namespace TrailKeeper.Services.Core;

public class FavoriteService : IFavoriteService
{
    private readonly TrailKeeperDbContext dbContext;

    public FavoriteService(TrailKeeperDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<FavoriteButtonViewModel> GetButtonAsync(int trailId, string? userId)
    {
        IQueryable<Favorite> favorites = dbContext.Favorites
            .AsNoTracking()
            .Where(f => f.TrailId == trailId);

        return new FavoriteButtonViewModel
        {
            TrailId = trailId,
            FavoritesCount = await favorites.CountAsync(),
            IsAuthenticated = userId != null,
            IsFavorite = userId != null && await favorites.AnyAsync(f => f.UserId == userId)
        };
    }

    public async Task<IEnumerable<TrailListItemViewModel>> GetFavoritesAsync(string userId)
    {
        return await dbContext.Favorites
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedOn)
            .Select(f => f.Trail)
            .Select(TrailProjections.ListItem)
            .ToListAsync();
    }

    public async Task<ToggleFavoriteResult> ToggleAsync(int trailId, string userId)
    {
        Favorite? existing = await dbContext.Favorites.FindAsync(userId, trailId);

        if (existing != null)
        {
            dbContext.Favorites.Remove(existing);
            await dbContext.SaveChangesAsync();
            return ToggleFavoriteResult.Removed;
        }

        if (!await dbContext.Trails.AnyAsync(t => t.Id == trailId))
        {
            return ToggleFavoriteResult.TrailNotFound;
        }

        dbContext.Favorites.Add(new Favorite
        {
            UserId = userId,
            TrailId = trailId,
            CreatedOn = DateTime.UtcNow
        });

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // A parallel request (a double click) already saved it; the primary key rejected the duplicate.
        }

        return ToggleFavoriteResult.Added;
    }
}