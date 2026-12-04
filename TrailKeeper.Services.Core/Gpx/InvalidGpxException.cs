namespace TrailKeeper.Services.Core.Gpx;

public class InvalidGpxException : Exception
{
    public InvalidGpxException(string message)
        : base(message)
    {
    }
}