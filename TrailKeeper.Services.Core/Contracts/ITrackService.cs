using TrailKeeper.Services.Core.Gpx;
using TrailKeeper.Web.ViewModels.Tracks;

namespace TrailKeeper.Services.Core.Contracts;

public interface ITrackService
{
    Task<TrackInfoViewModel?> GetInfoAsync(int trailId);

    Task<string?> GetPointsJsonAsync(int trailId);

    /// <returns>False when the trail does not exist.</returns>
    /// <exception cref="InvalidGpxException">The content is not a usable GPX track.</exception>
    Task<bool> SaveAsync(int trailId, string fileName, Stream content);

    Task<bool> DeleteAsync(int trailId);

    Task<TrackPoint?> GetStartPointAsync(int trailId);

    Task<TrackFile?> GetGpxFileAsync(int trailId);
}
