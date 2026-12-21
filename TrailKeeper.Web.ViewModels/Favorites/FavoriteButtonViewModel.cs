namespace TrailKeeper.Web.ViewModels.Favorites;

public class FavoriteButtonViewModel
{
    public int TrailId { get; set; }

    public int FavoritesCount { get; set; }

    public bool IsAuthenticated { get; set; }

    public bool IsFavorite { get; set; }
}