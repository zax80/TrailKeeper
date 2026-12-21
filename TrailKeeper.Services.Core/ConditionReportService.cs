using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Conditions;
using static TrailKeeper.GCommon.ApplicationConstants;

namespace TrailKeeper.Services.Core;

public class ConditionReportService : IConditionReportService
{
    private const int MaxReportsShown = 10;

    private static readonly TimeSpan MinimumTimeBetweenReports = TimeSpan.FromHours(24);

    private readonly TrailKeeperDbContext dbContext;
    private readonly TimeProvider timeProvider;

    public ConditionReportService(TrailKeeperDbContext dbContext, TimeProvider timeProvider)
    {
        this.dbContext = dbContext;
        this.timeProvider = timeProvider;
    }

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<ConditionSectionViewModel> GetSectionAsync(int trailId, string? userId, bool isAdministrator)
    {
        DateTime now = UtcNow;
        DateTime activeSince = now.AddDays(-ConditionReportLifetimeDays);

        var reports = await dbContext.TrailConditionReports
            .AsNoTracking()
            .Where(r => r.TrailId == trailId && r.ReportedOn >= activeSince)
            .OrderByDescending(r => r.ReportedOn)
            .ThenByDescending(r => r.Id)
            .Take(MaxReportsShown)
            .Select(r => new { r.Id, r.UserId, r.User.UserName, r.Condition, r.Note, r.ReportedOn })
            .ToListAsync();

        return new ConditionSectionViewModel
        {
            TrailId = trailId,
            IsAuthenticated = userId != null,
            CanReport = userId != null && !await HasRecentReportAsync(trailId, userId, now),
            Reports = reports
                .Select(r => new ConditionReportViewModel
                {
                    Id = r.Id,
                    Condition = r.Condition,
                    Note = r.Note,
                    AuthorName = UserDisplayName.From(r.UserName),
                    DaysAgo = (int)(now.Date - r.ReportedOn.Date).TotalDays,
                    CanDelete = isAdministrator || r.UserId == userId
                })
                .ToList()
        };
    }

    public async Task<ConditionReportResult> CreateAsync(int trailId, string userId, ConditionReportFormViewModel model)
    {
        if (!await dbContext.Trails.AnyAsync(t => t.Id == trailId))
        {
            return ConditionReportResult.TrailNotFound;
        }

        DateTime now = UtcNow;

        if (await HasRecentReportAsync(trailId, userId, now))
        {
            return ConditionReportResult.TooSoon;
        }

        dbContext.TrailConditionReports.Add(new TrailConditionReport
        {
            TrailId = trailId,
            UserId = userId,
            Condition = model.Condition!.Value,
            Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim(),
            ReportedOn = now
        });

        await dbContext.SaveChangesAsync();
        return ConditionReportResult.Created;
    }

    public async Task<int?> DeleteAsync(int reportId, string userId, bool isAdministrator)
    {
        TrailConditionReport? report = await dbContext.TrailConditionReports.FirstOrDefaultAsync(r => r.Id == reportId);

        if (report == null || (!isAdministrator && report.UserId != userId))
        {
            return null;
        }

        int trailId = report.TrailId;

        dbContext.TrailConditionReports.Remove(report);
        await dbContext.SaveChangesAsync();

        return trailId;
    }

    private Task<bool> HasRecentReportAsync(int trailId, string userId, DateTime now)
    {
        DateTime since = now - MinimumTimeBetweenReports;

        return dbContext.TrailConditionReports
            .AnyAsync(r => r.TrailId == trailId && r.UserId == userId && r.ReportedOn > since);
    }
}