using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using TrailKeeper.Data;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Shared;
using TrailKeeper.Web.ViewModels.Trails;
using static TrailKeeper.GCommon.ValidationConstants;

namespace TrailKeeper.Services.Core;

public class TrailService : ITrailService
{
    private const int PageSize = 9;

    private readonly TrailKeeperDbContext dbContext;

    public TrailService(TrailKeeperDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    private static readonly Expression<Func<Trail, TrailListItemViewModel>> ListItemProjection =
        t => new TrailListItemViewModel
        {
            Id = t.Id,
            Name = t.Name,
            RegionName = t.Region.Name,
            DifficultyName = t.Difficulty.Name,
            LengthKm = t.LengthKm,
            DurationHours = t.DurationHours
        };

    public async Task<IEnumerable<TrailListItemViewModel>> GetLatestAsync(int count)
    {
        return await dbContext.Trails
            .AsNoTracking()
            .OrderByDescending(t => t.CreatedOn)
            .Take(count)
            .Select(ListItemProjection)
            .ToListAsync();
    }

    public async Task<TrailDetailsViewModel?> GetDetailsAsync(int id)
    {
        TrailDetailsViewModel? details = await dbContext.Trails
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TrailDetailsViewModel
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                StartPoint = t.StartPoint,
                LengthKm = t.LengthKm,
                ElevationGainM = t.ElevationGainM,
                DurationHours = t.DurationHours,
                IsLoop = t.IsLoop,
                RegionName = t.Region.Name,
                DifficultyName = t.Difficulty.Name,
                CreatedOn = t.CreatedOn,
                CreatorId = t.CreatorId,
                CreatorName = t.Creator != null ? t.Creator.UserName! : "Unknown"
            })
            .FirstOrDefaultAsync();

        if (details != null)
        {
            details.EstimatedDurationHours = HikingTime.EstimateHours(details.LengthKm, details.ElevationGainM);
        }

        return details;
    }

    public async Task<TrailFormViewModel?> GetForEditAsync(int id)
    {
        return await dbContext.Trails
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TrailFormViewModel
            {
                Name = t.Name,
                Description = t.Description,
                StartPoint = t.StartPoint,
                LengthKm = t.LengthKm,
                ElevationGainM = t.ElevationGainM,
                DurationHours = t.DurationHours,
                IsLoop = t.IsLoop,
                RegionId = t.RegionId,
                DifficultyId = t.DifficultyId
            })
            .FirstOrDefaultAsync();
    }

    public async Task<TrailDeleteViewModel?> GetForDeleteAsync(int id)
    {
        return await dbContext.Trails
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TrailDeleteViewModel
            {
                Id = t.Id,
                Name = t.Name,
                RegionName = t.Region.Name
            })
            .FirstOrDefaultAsync();
    }

    public async Task CreateAsync(TrailFormViewModel model, string userId)
    {
        var trail = new Trail
        {
            Name = model.Name,
            Description = model.Description,
            StartPoint = model.StartPoint,
            LengthKm = model.LengthKm,
            ElevationGainM = model.ElevationGainM,
            DurationHours = model.DurationHours,
            IsLoop = model.IsLoop,
            RegionId = model.RegionId,
            DifficultyId = model.DifficultyId,
            CreatedOn = DateTime.UtcNow,
            CreatorId = userId
        };

        await dbContext.Trails.AddAsync(trail);
        await dbContext.SaveChangesAsync();
    }

    public Task<bool> IsCreatorAsync(int id, string userId)
    => dbContext.Trails.AnyAsync(t => t.Id == id && t.CreatorId == userId);

    public async Task<bool> UpdateAsync(int id, TrailFormViewModel model)
    {
        var trail = await dbContext.Trails.FindAsync(id);
        if (trail == null)
        {
            return false;
        }

        trail.Name = model.Name;
        trail.Description = model.Description;
        trail.StartPoint = model.StartPoint;
        trail.LengthKm = model.LengthKm;
        trail.ElevationGainM = model.ElevationGainM;
        trail.DurationHours = model.DurationHours;
        trail.IsLoop = model.IsLoop;
        trail.RegionId = model.RegionId;
        trail.DifficultyId = model.DifficultyId;

        await dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var trail = await dbContext.Trails.FindAsync(id);
        if (trail == null)
        {
            return false;
        }

        dbContext.Trails.Remove(trail);
        await dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<PagedResult<TrailListItemViewModel>> GetPagedAsync(TrailQueryViewModel query)
    {
        IQueryable<Trail> trails = ApplyFilters(dbContext.Trails.AsNoTracking(), query);

        trails = ApplySorting(trails, query.Sorting);

        int totalCount = await trails.CountAsync();
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        int page = Math.Clamp(query.Page, 1, totalPages);

        List<TrailListItemViewModel> items = await trails
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(TrailProjections.ListItem)
            .ToListAsync();

        return new PagedResult<TrailListItemViewModel>
        {
            Items = items,
            Page = page,
            PageSize = PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<TrailMapViewModel> GetMapAsync(TrailQueryViewModel query)
    {
        IQueryable<Trail> trails = ApplyFilters(dbContext.Trails.AsNoTracking(), query);

        List<TrailMapMarkerViewModel> markers = await trails
            .Where(t => t.Track != null)
            .OrderBy(t => t.Name)
            .Select(t => new TrailMapMarkerViewModel
            {
                Id = t.Id,
                Name = t.Name,
                RegionName = t.Region.Name,
                DifficultyName = t.Difficulty.Name,
                DifficultyLevel = t.Difficulty.Level,
                LengthKm = t.LengthKm,
                Latitude = t.Track!.StartLatitude,
                Longitude = t.Track.StartLongitude
            })
            .ToListAsync();

        return new TrailMapViewModel
        {
            Query = query,
            Markers = markers,
            TrailsWithoutRoute = await trails.CountAsync(t => t.Track == null)
        };
    }

    private static IQueryable<Trail> ApplySorting(IQueryable<Trail> trails, TrailSorting sorting)
    {
        // Id is the final tie-breaker so that paging is stable between requests.
        return sorting switch
        {
            TrailSorting.Newest => trails.OrderByDescending(t => t.CreatedOn).ThenBy(t => t.Id),
            TrailSorting.ShortestFirst => trails.OrderBy(t => t.LengthKm).ThenBy(t => t.Id),
            TrailSorting.LongestFirst => trails.OrderByDescending(t => t.LengthKm).ThenBy(t => t.Id),
            TrailSorting.EasiestFirst => trails.OrderBy(t => t.Difficulty.Level).ThenBy(t => t.Id),
            _ => trails.OrderBy(t => t.Name).ThenBy(t => t.Id)
        };
    }

    private static string? NormalizeSearchTerm(string? searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return null;
        }

        string term = searchTerm.Trim();

        return term.Length > TrailSearchTermMaxLength ? term[..TrailSearchTermMaxLength] : term;
    }
    private static IQueryable<Trail> ApplyFilters(IQueryable<Trail> trails, TrailQueryViewModel query)
    {
        string? term = NormalizeSearchTerm(query.SearchTerm);
        if (term != null)
        {
            trails = trails.Where(t =>
                t.Name.Contains(term) ||
                t.StartPoint.Contains(term) ||
                t.Region.Name.Contains(term));
        }

        if (query.RegionId.HasValue)
        {
            trails = trails.Where(t => t.RegionId == query.RegionId.Value);
        }

        if (query.DifficultyId.HasValue)
        {
            trails = trails.Where(t => t.DifficultyId == query.DifficultyId.Value);
        }

        return trails;
    }
}
