using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Admin;

namespace TrailKeeper.Services.Core;

public class DifficultyService : IDifficultyService
{
    private readonly TrailKeeperDbContext dbContext;

    public DifficultyService(TrailKeeperDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<IEnumerable<DifficultyListItemViewModel>> GetAllAsync()
    {
        return await dbContext.Difficulties
            .AsNoTracking()
            .OrderBy(d => d.Level)
            .Select(d => new DifficultyListItemViewModel
            {
                Id = d.Id,
                Name = d.Name,
                Level = d.Level,
                TrailsCount = d.Trails.Count
            })
            .ToListAsync();
    }

    public async Task<DifficultyFormViewModel?> GetForEditAsync(int id)
    {
        return await dbContext.Difficulties
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DifficultyFormViewModel
            {
                Name = d.Name,
                Level = d.Level
            })
            .FirstOrDefaultAsync();
    }

    public async Task<DifficultyDeleteViewModel?> GetForDeleteAsync(int id)
    {
        return await dbContext.Difficulties
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DifficultyDeleteViewModel
            {
                Id = d.Id,
                Name = d.Name,
                TrailsCount = d.Trails.Count
            })
            .FirstOrDefaultAsync();
    }

    public Task<bool> NameExistsAsync(string name, int? excludeId = null)
    {
        var query = dbContext.Difficulties.Where(d => d.Name == name);

        if (excludeId.HasValue)
        {
            query = query.Where(d => d.Id != excludeId.Value);
        }

        return query.AnyAsync();
    }

    public async Task CreateAsync(DifficultyFormViewModel model)
    {
        var difficulty = new Difficulty
        {
            Name = model.Name.Trim(),
            Level = model.Level
        };

        await dbContext.Difficulties.AddAsync(difficulty);
        await dbContext.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(int id, DifficultyFormViewModel model)
    {
        var difficulty = await dbContext.Difficulties.FindAsync(id);
        if (difficulty == null)
        {
            return false;
        }

        difficulty.Name = model.Name.Trim();
        difficulty.Level = model.Level;

        await dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<DeleteResult> DeleteAsync(int id)
    {
        var difficulty = await dbContext.Difficulties.FindAsync(id);
        if (difficulty == null)
        {
            return DeleteResult.NotFound;
        }

        if (await dbContext.Trails.AnyAsync(t => t.DifficultyId == id))
        {
            return DeleteResult.InUse;
        }

        dbContext.Difficulties.Remove(difficulty);
        await dbContext.SaveChangesAsync();
        return DeleteResult.Deleted;
    }
}