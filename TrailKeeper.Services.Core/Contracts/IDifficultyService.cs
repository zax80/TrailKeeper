using TrailKeeper.Web.ViewModels.Admin;

namespace TrailKeeper.Services.Core.Contracts;

public interface IDifficultyService
{
    Task<IEnumerable<DifficultyListItemViewModel>> GetAllAsync();

    Task<DifficultyFormViewModel?> GetForEditAsync(int id);

    Task<DifficultyDeleteViewModel?> GetForDeleteAsync(int id);

    Task<bool> NameExistsAsync(string name, int? excludeId = null);

    Task CreateAsync(DifficultyFormViewModel model);

    Task<bool> UpdateAsync(int id, DifficultyFormViewModel model);

    Task<DeleteResult> DeleteAsync(int id);
}