using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Admin;

namespace TrailKeeper.Services.Core;

public class DashboardService : IDashboardService
{
    private readonly TrailKeeperDbContext dbContext;

    public DashboardService(TrailKeeperDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<DashboardViewModel> GetStatisticsAsync()
    {
        return new DashboardViewModel
        {
            TrailsCount = await dbContext.Trails.CountAsync(),
            RegionsCount = await dbContext.Regions.CountAsync(),
            DifficultiesCount = await dbContext.Difficulties.CountAsync(),
            UsersCount = await dbContext.Users.CountAsync()
        };
    }
}