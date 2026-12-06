using TrailKeeper.Web.ViewModels.Reviews;

namespace TrailKeeper.Services.Core.Contracts;

public interface IReviewService
{
    Task<ReviewSectionViewModel> GetSectionAsync(int trailId, string? userId, bool isAdministrator);

    /// <returns>False when the trail does not exist or the user has already reviewed it.</returns>
    Task<bool> CreateAsync(int trailId, string userId, ReviewFormViewModel model);

    /// <returns>The trail id when deleted; null when the review is missing or not deletable by this user.</returns>
    Task<int?> DeleteAsync(int reviewId, string userId, bool isAdministrator);
}