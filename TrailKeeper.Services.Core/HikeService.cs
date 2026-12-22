using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Hikes;

namespace TrailKeeper.Services.Core;

public class HikeService : IHikeService
{
    private const int EverestHeightM = 8849;

    private static readonly DateOnly EarliestHikeDate = new(1950, 1, 1);

    private readonly TrailKeeperDbContext dbContext;
    private readonly TimeProvider timeProvider;

    public HikeService(TrailKeeperDbContext dbContext, TimeProvider timeProvider)
    {
        this.dbContext = dbContext;
        this.timeProvider = timeProvider;
    }

    private DateOnly TodayUtc => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

    public async Task<HikeButtonViewModel> GetButtonAsync(int trailId, string? userId)
    {
        var model = new HikeButtonViewModel
        {
            TrailId = trailId,
            IsAuthenticated = userId != null,
            Today = TodayUtc
        };

        if (userId == null)
        {
            return model;
        }

        var dates = await dbContext.CompletedHikes
            .AsNoTracking()
            .Where(h => h.TrailId == trailId && h.UserId == userId)
            .Select(h => h.HikedOn)
            .ToListAsync();

        model.TimesHiked = dates.Count;
        model.LastHikedOn = dates.Count > 0 ? dates.Max() : null;

        return model;
    }

    public async Task<HikeLogResult> LogAsync(int trailId, string userId, HikeFormViewModel model)
    {
        DateOnly hikedOn = model.HikedOn!.Value;

        // One day of tolerance: the server runs on UTC, while a hiker in Bulgaria is already in tomorrow after 22:00.
        if (hikedOn > TodayUtc.AddDays(1))
        {
            return HikeLogResult.DateInFuture;
        }

        if (hikedOn < EarliestHikeDate)
        {
            return HikeLogResult.DateTooOld;
        }

        if (!await dbContext.Trails.AnyAsync(t => t.Id == trailId))
        {
            return HikeLogResult.TrailNotFound;
        }

        if (await dbContext.CompletedHikes.AnyAsync(h => h.UserId == userId && h.TrailId == trailId && h.HikedOn == hikedOn))
        {
            return HikeLogResult.AlreadyLogged;
        }

        dbContext.CompletedHikes.Add(new CompletedHike
        {
            UserId = userId,
            TrailId = trailId,
            HikedOn = hikedOn,
            CreatedOn = timeProvider.GetUtcNow().UtcDateTime
        });

        try
        {
            await dbContext.SaveChangesAsync();
            return HikeLogResult.Logged;
        }
        catch (DbUpdateException)
        {
            // A double click passed the check above; the unique index rejected the second insert.
            return HikeLogResult.AlreadyLogged;
        }
    }

    public async Task<MyHikesViewModel> GetMyHikesAsync(string userId)
    {
        // A personal log is small, so the statistics are computed in memory from one query.
        var hikes = await dbContext.CompletedHikes
            .AsNoTracking()
            .Where(h => h.UserId == userId)
            .OrderByDescending(h => h.HikedOn)
            .ThenByDescending(h => h.Id)
            .Select(h => new
            {
                Item = new HikeListItemViewModel
                {
                    Id = h.Id,
                    TrailId = h.TrailId,
                    TrailName = h.Trail.Name,
                    RegionName = h.Trail.Region.Name,
                    HikedOn = h.HikedOn,
                    LengthKm = h.Trail.LengthKm,
                    ElevationGainM = h.Trail.ElevationGainM
                },
                h.Trail.RegionId
            })
            .ToListAsync();

        int year = TodayUtc.Year;
        var items = hikes.Select(h => h.Item).ToList();
        HikeTotalsViewModel allTime = Totals(items);

        int regionsCount = await dbContext.Regions.CountAsync();
        int regionsHiked = hikes.Select(h => h.RegionId).Distinct().Count();

        return new MyHikesViewModel
        {
            Year = year,
            AllTime = allTime,
            ThisYear = Totals(items.Where(h => h.HikedOn.Year == year).ToList()),
            Hikes = items,
            Milestones = new[]
            {
                Milestone("First steps", "Log your first hike.", allTime.Hikes, 1, "hike"),
                Milestone("Explorer", "Hike 10 different trails.", allTime.DistinctTrails, 10, "trails"),
                Milestone("Hundred kilometres", "Walk 100 km in total.", allTime.DistanceKm, 100, "km"),
                Milestone("Everest", $"Climb {EverestHeightM:N0} m in total, the height of Everest.", allTime.AscentM, EverestHeightM, "m"),
                Milestone("All regions", "Hike in every region.", regionsHiked, Math.Max(regionsCount, 1), "regions")
            }
        };
    }

    public async Task<bool> DeleteAsync(int hikeId, string userId)
    {
        CompletedHike? hike = await dbContext.CompletedHikes
            .FirstOrDefaultAsync(h => h.Id == hikeId && h.UserId == userId);

        if (hike == null)
        {
            return false;
        }

        dbContext.CompletedHikes.Remove(hike);
        await dbContext.SaveChangesAsync();
        return true;
    }

    private static HikeTotalsViewModel Totals(IReadOnlyCollection<HikeListItemViewModel> hikes) => new()
    {
        Hikes = hikes.Count,
        DistinctTrails = hikes.Select(h => h.TrailId).Distinct().Count(),
        DistanceKm = hikes.Sum(h => h.LengthKm),
        AscentM = hikes.Sum(h => h.ElevationGainM)
    };

    private static MilestoneViewModel Milestone(string title, string description, decimal value, decimal target, string unit)
    {
        decimal shown = Math.Min(value, target);

        return new MilestoneViewModel
        {
            Title = title,
            Description = description,
            IsAchieved = value >= target,
            Progress = string.Create(CultureInfo.InvariantCulture, $"{shown:#,0.#} / {target:#,0} {unit}")
        };
    }
}