using TrailKeeper.Web.ViewModels.Admin;

namespace TrailKeeper.Services.Core.Contracts;

public interface IRegionService
{
    Task<IEnumerable<RegionListItemViewModel>> GetAllAsync();

    Task<RegionFormViewModel?> GetForEditAsync(int id);

    Task<RegionDeleteViewModel?> GetForDeleteAsync(int id);

    Task<bool> NameExistsAsync(string name, int? excludeId = null);

    Task CreateAsync(RegionFormViewModel model);

    Task<bool> UpdateAsync(int id, RegionFormViewModel model);

    Task<DeleteResult> DeleteAsync(int id);
}