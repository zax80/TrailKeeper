using TrailKeeper.Web.ViewModels.Conditions;

namespace TrailKeeper.Services.Core.Contracts;

public interface IConditionReportService
{
    Task<ConditionSectionViewModel> GetSectionAsync(int trailId, string? userId, bool isAdministrator);

    Task<ConditionReportResult> CreateAsync(int trailId, string userId, ConditionReportFormViewModel model);

    /// <returns>The trail id when deleted; null when the report is missing or not deletable by this user.</returns>
    Task<int?> DeleteAsync(int reportId, string userId, bool isAdministrator);
}