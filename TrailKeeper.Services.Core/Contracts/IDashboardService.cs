using TrailKeeper.Web.ViewModels.Admin;

namespace TrailKeeper.Services.Core.Contracts;

public interface IDashboardService
{
    Task<DashboardViewModel> GetStatisticsAsync();
}