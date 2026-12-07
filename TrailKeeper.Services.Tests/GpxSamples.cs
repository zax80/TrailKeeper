using System.Globalization;
using System.Text;

namespace TrailKeeper.Services.Tests;

internal static class GpxSamples
{
    public static string Create(params (double Lat, double Lon, double? Ele)[] points)
    {
        var builder = new StringBuilder();
        builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        builder.Append("<gpx version=\"1.1\" creator=\"tests\" xmlns=\"http://www.topografix.com/GPX/1/1\"><trk><trkseg>");

        foreach (var (lat, lon, ele) in points)
        {
            builder.Append(CultureInfo.InvariantCulture, $"<trkpt lat=\"{lat}\" lon=\"{lon}\">");

            if (ele.HasValue)
            {
                builder.Append(CultureInfo.InvariantCulture, $"<ele>{ele.Value}</ele>");
            }

            builder.Append("</trkpt>");
        }

        builder.Append("</trkseg></trk></gpx>");

        return builder.ToString();
    }

    public static MemoryStream ToStream(string xml) => new(Encoding.UTF8.GetBytes(xml));

    // A short, valid route of roughly 2.2 km that climbs 30 m.
    public static string ValidRoute() => Create(
        (42.00, 23.00, 1000),
        (42.01, 23.00, 1015),
        (42.02, 23.00, 1030));
}