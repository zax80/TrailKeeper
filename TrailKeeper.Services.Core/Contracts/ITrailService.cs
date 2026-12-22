using TrailKeeper.Web.ViewModels.Trails;
using TrailKeeper.Web.ViewModels.Shared;

namespace TrailKeeper.Services.Core.Contracts;

public interface ITrailService
{
    Task<IEnumerable<TrailListItemViewModel>> GetLatestAsync(int count);

    Task<TrailDetailsViewModel?> GetDetailsAsync(int id);

    Task<TrailFormViewModel?> GetForEditAsync(int id);

    Task<TrailDeleteViewModel?> GetForDeleteAsync(int id);

    Task CreateAsync(TrailFormViewModel model, string userId);

    Task<bool> IsCreatorAsync(int id, string userId);

    Task<bool> UpdateAsync(int id, TrailFormViewModel model);

    Task<bool> DeleteAsync(int id);

    Task<PagedResult<TrailListItemViewModel>> GetPagedAsync(TrailQueryViewModel query);

    Task<TrailMapViewModel> GetMapAsync(TrailQueryViewModel query);
}