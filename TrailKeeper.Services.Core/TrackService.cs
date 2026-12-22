using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Services.Core.Gpx;
using TrailKeeper.Web.ViewModels.Tracks;
using static TrailKeeper.GCommon.ValidationConstants;

namespace TrailKeeper.Services.Core;

public class TrackService : ITrackService
{
    private readonly TrailKeeperDbContext dbContext;
    private readonly IGpxParser gpxParser;

    public TrackService(TrailKeeperDbContext dbContext, IGpxParser gpxParser)
    {
        this.dbContext = dbContext;
        this.gpxParser = gpxParser;
    }

    public async Task<TrackInfoViewModel?> GetInfoAsync(int trailId)
    {
        return await dbContext.TrailTracks
            .AsNoTracking()
            .Where(t => t.TrailId == trailId)
            .Select(t => new TrackInfoViewModel
            {
                FileName = t.FileName,
                DistanceKm = t.DistanceKm,
                ElevationGainM = t.ElevationGainM,
                PointsCount = t.PointsCount,
                UploadedOn = t.UploadedOn
            })
            .FirstOrDefaultAsync();
    }

    public async Task<string?> GetPointsJsonAsync(int trailId)
    {
        return await dbContext.TrailTracks
            .AsNoTracking()
            .Where(t => t.TrailId == trailId)
            .Select(t => t.PointsJson)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> SaveAsync(int trailId, string fileName, Stream content)
    {
        if (!await dbContext.Trails.AnyAsync(t => t.Id == trailId))
        {
            return false;
        }

        ParsedTrack parsed = gpxParser.Parse(content);

        TrailTrack? track = await dbContext.TrailTracks.FirstOrDefaultAsync(t => t.TrailId == trailId);
        if (track == null)
        {
            track = new TrailTrack { TrailId = trailId };
            await dbContext.TrailTracks.AddAsync(track);
        }

        track.FileName = NormalizeFileName(fileName);
        track.PointsJson = SerializePoints(parsed.Points);
        track.PointsCount = parsed.Points.Count;
        track.DistanceKm = parsed.DistanceKm;
        track.ElevationGainM = parsed.ElevationGainM;
        track.UploadedOn = DateTime.UtcNow;

        await dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int trailId)
    {
        TrailTrack? track = await dbContext.TrailTracks.FirstOrDefaultAsync(t => t.TrailId == trailId);
        if (track == null)
        {
            return false;
        }

        dbContext.TrailTracks.Remove(track);
        await dbContext.SaveChangesAsync();
        return true;
    }

    private static string NormalizeFileName(string fileName)
    {
        string name = Path.GetFileName(fileName.Trim());

        if (string.IsNullOrEmpty(name))
        {
            return "track.gpx";
        }

        return name.Length > TrackFileNameMaxLength ? name[..TrackFileNameMaxLength] : name;
    }

    private static string SerializePoints(IEnumerable<TrackPoint> points)
    {
        var compact = points.Select(p => new double?[]
        {
            Math.Round(p.Latitude, 6),
            Math.Round(p.Longitude, 6),
            p.Elevation is double elevation ? Math.Round(elevation, 1) : (double?)null
        });

        return JsonSerializer.Serialize(compact);
    }

    public async Task<TrackPoint?> GetStartPointAsync(int trailId)
    {
        string? pointsJson = await GetPointsJsonAsync(trailId);
        if (pointsJson == null)
        {
            return null;
        }

        using JsonDocument document = JsonDocument.Parse(pointsJson);
        JsonElement points = document.RootElement;

        if (points.GetArrayLength() == 0)
        {
            return null;
        }

        JsonElement first = points[0];
        double? elevation = first.GetArrayLength() > 2 && first[2].ValueKind == JsonValueKind.Number
            ? first[2].GetDouble()
            : null;

        return new TrackPoint(first[0].GetDouble(), first[1].GetDouble(), elevation);
    }

    public async Task<TrackFile?> GetGpxFileAsync(int trailId)
    {
        var track = await dbContext.TrailTracks
            .AsNoTracking()
            .Where(t => t.TrailId == trailId)
            .Select(t => new { t.FileName, t.PointsJson, TrailName = t.Trail.Name })
            .FirstOrDefaultAsync();

        if (track == null)
        {
            return null;
        }

        byte[] content = GpxWriter.Write(track.TrailName, DeserializePoints(track.PointsJson));

        return new TrackFile(track.FileName, content);
    }

    private static IEnumerable<TrackPoint> DeserializePoints(string pointsJson)
    {
        double?[][] points = JsonSerializer.Deserialize<double?[][]>(pointsJson) ?? Array.Empty<double?[]>();

        return points
            .Where(p => p.Length >= 2 && p[0].HasValue && p[1].HasValue)
            .Select(p => new TrackPoint(p[0]!.Value, p[1]!.Value, p.Length > 2 ? p[2] : null));
    }
}