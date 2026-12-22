using TrailKeeper.Web.ViewModels.Hikes;

namespace TrailKeeper.Services.Core.Contracts;

public interface IHikeService
{
    Task<HikeButtonViewModel> GetButtonAsync(int trailId, string? userId);

    Task<HikeLogResult> LogAsync(int trailId, string userId, HikeFormViewModel model);

    Task<MyHikesViewModel> GetMyHikesAsync(string userId);

    /// <returns>False when the hike doesn't exist or belongs to another user.</returns>
    Task<bool> DeleteAsync(int hikeId, string userId);
}