using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Admin;

namespace TrailKeeper.Services.Core;

public class RegionService : IRegionService
{
    private readonly TrailKeeperDbContext dbContext;

    public RegionService(TrailKeeperDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<IEnumerable<RegionListItemViewModel>> GetAllAsync()
    {
        return await dbContext.Regions
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new RegionListItemViewModel
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                TrailsCount = r.Trails.Count
            })
            .ToListAsync();
    }

    public async Task<RegionFormViewModel?> GetForEditAsync(int id)
    {
        return await dbContext.Regions
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RegionFormViewModel
            {
                Name = r.Name,
                Description = r.Description
            })
            .FirstOrDefaultAsync();
    }

    public async Task<RegionDeleteViewModel?> GetForDeleteAsync(int id)
    {
        return await dbContext.Regions
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RegionDeleteViewModel
            {
                Id = r.Id,
                Name = r.Name,
                TrailsCount = r.Trails.Count
            })
            .FirstOrDefaultAsync();
    }

    public Task<bool> NameExistsAsync(string name, int? excludeId = null)
    {
        var query = dbContext.Regions.Where(r => r.Name == name);

        if (excludeId.HasValue)
        {
            query = query.Where(r => r.Id != excludeId.Value);
        }

        return query.AnyAsync();
    }

    public async Task CreateAsync(RegionFormViewModel model)
    {
        var region = new Region
        {
            Name = model.Name.Trim(),
            Description = model.Description?.Trim()
        };

        await dbContext.Regions.AddAsync(region);
        await dbContext.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(int id, RegionFormViewModel model)
    {
        var region = await dbContext.Regions.FindAsync(id);
        if (region == null)
        {
            return false;
        }

        region.Name = model.Name.Trim();
        region.Description = model.Description?.Trim();

        await dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<DeleteResult> DeleteAsync(int id)
    {
        var region = await dbContext.Regions.FindAsync(id);
        if (region == null)
        {
            return DeleteResult.NotFound;
        }

        if (await dbContext.Trails.AnyAsync(t => t.RegionId == id))
        {
            return DeleteResult.InUse;
        }

        dbContext.Regions.Remove(region);
        await dbContext.SaveChangesAsync();
        return DeleteResult.Deleted;
    }
}