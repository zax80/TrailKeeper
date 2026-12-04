namespace TrailKeeper.Services.Core.Gpx;

public interface IGpxParser
{
    /// <exception cref="InvalidGpxException">The stream is not a usable GPX track.</exception>
    ParsedTrack Parse(Stream stream);
}