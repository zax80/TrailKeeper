using TrailKeeper.Web.ViewModels.Favorites;
using TrailKeeper.Web.ViewModels.Trails;

namespace TrailKeeper.Services.Core.Contracts;

public interface IFavoriteService
{
    Task<FavoriteButtonViewModel> GetButtonAsync(int trailId, string? userId);

    Task<IEnumerable<TrailListItemViewModel>> GetFavoritesAsync(string userId);

    Task<ToggleFavoriteResult> ToggleAsync(int trailId, string userId);
}