using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Services.Core.Gpx;
using TrailKeeper.Web.Infrastructure;
using static TrailKeeper.GCommon.ValidationConstants;

namespace TrailKeeper.Web.Controllers;

[Authorize]
public class TracksController : Controller
{
    private const string GpxExtension = ".gpx";

    private readonly ITrackService trackService;
    private readonly ITrailService trailService;

    public TracksController(ITrackService trackService, ITrailService trailService)
    {
        this.trackService = trackService;
        this.trailService = trailService;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Points(int trailId)
    {
        string? pointsJson = await trackService.GetPointsJsonAsync(trailId);
        if (pointsJson == null)
        {
            return NotFound();
        }

        return Content(pointsJson, "application/json");
    }

    [HttpPost]
    [RequestSizeLimit(TrackMaxFileSizeBytes + 16 * 1024)]
    public async Task<IActionResult> Upload(int trailId, IFormFile? gpxFile)
    {
        if (!await trailService.CanManageAsync(User, trailId))
        {
            return Forbid();
        }

        string? error = ValidateFile(gpxFile);
        if (error != null)
        {
            TempData["Error"] = error;
            return RedirectToTrail(trailId);
        }

        try
        {
            await using Stream stream = gpxFile!.OpenReadStream();
            bool saved = await trackService.SaveAsync(trailId, gpxFile.FileName, stream);

            if (!saved)
            {
                return NotFound();
            }

            TempData["Success"] = "Route uploaded successfully.";
        }
        catch (InvalidGpxException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToTrail(trailId);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int trailId)
    {
        if (!await trailService.CanManageAsync(User, trailId))
        {
            return Forbid();
        }

        bool deleted = await trackService.DeleteAsync(trailId);
        if (!deleted)
        {
            return NotFound();
        }

        TempData["Success"] = "Route removed.";
        return RedirectToTrail(trailId);
    }

    private static string? ValidateFile(IFormFile? file)
    {
        if (file == null || file.Length == 0)
        {
            return "Please choose a GPX file to upload.";
        }

        if (file.Length > TrackMaxFileSizeBytes)
        {
            return $"The file is too large. The maximum size is {TrackMaxFileSizeBytes / (1024 * 1024)} MB.";
        }

        if (!string.Equals(Path.GetExtension(file.FileName), GpxExtension, StringComparison.OrdinalIgnoreCase))
        {
            return "Only .gpx files are supported.";
        }

        return null;
    }

    private IActionResult RedirectToTrail(int trailId)
    {
        return RedirectToAction("Details", "Trails", new { id = trailId });
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Download(int trailId)
    {
        TrackFile? file = await trackService.GetGpxFileAsync(trailId);
        if (file == null)
        {
            return NotFound();
        }

        return File(file.Content, "application/gpx+xml", file.FileName);
    }
}