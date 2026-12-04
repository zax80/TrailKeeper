using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using static TrailKeeper.GCommon.ValidationConstants;

namespace TrailKeeper.Services.Core.Gpx;

public class GpxParser : IGpxParser
{
    private const double EarthRadiusKm = 6371.0088;

    // Ignores GPS noise: small elevation changes do not count towards the total gain.
    private const double ElevationNoiseThresholdM = 3;

    public ParsedTrack Parse(Stream stream)
    {
        XDocument document = LoadDocument(stream);

        var points = document.Descendants()
            .Where(e => e.Name.LocalName == "trkpt")
            .Select(ParsePoint)
            .ToList();

        if (points.Count < 2)
        {
            throw new InvalidGpxException("The file does not contain a track with at least two points.");
        }

        return new ParsedTrack
        {
            Points = Downsample(points, TrackMaxPoints),
            DistanceKm = Math.Round((decimal)CalculateDistanceKm(points), 2),
            ElevationGainM = (int)Math.Round(CalculateElevationGain(points))
        };
    }

    private static XDocument LoadDocument(Stream stream)
    {
        // DTD processing is prohibited to protect against XXE and entity expansion attacks.
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 20_000_000
        };

        try
        {
            using var reader = XmlReader.Create(stream, settings);
            return XDocument.Load(reader);
        }
        catch (XmlException)
        {
            throw new InvalidGpxException("The file is not a valid GPX document.");
        }
    }

    private static TrackPoint ParsePoint(XElement element)
    {
        if (!TryParseNumber((string?)element.Attribute("lat"), out double latitude) ||
            !TryParseNumber((string?)element.Attribute("lon"), out double longitude))
        {
            throw new InvalidGpxException("The file contains a point with missing or invalid coordinates.");
        }

        if (latitude < -90 || latitude > 90 || longitude < -180 || longitude > 180)
        {
            throw new InvalidGpxException("The file contains a point outside the valid coordinate range.");
        }

        double? elevation = null;
        XElement? elevationElement = element.Elements().FirstOrDefault(e => e.Name.LocalName == "ele");

        if (elevationElement != null && TryParseNumber(elevationElement.Value, out double parsedElevation))
        {
            elevation = parsedElevation;
        }

        return new TrackPoint(latitude, longitude, elevation);
    }

    private static bool TryParseNumber(string? text, out double value)
    {
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && double.IsFinite(value);
    }

    private static double CalculateDistanceKm(IReadOnlyList<TrackPoint> points)
    {
        double total = 0;

        for (int i = 1; i < points.Count; i++)
        {
            total += Haversine(points[i - 1], points[i]);
        }

        return total;
    }

    private static double Haversine(TrackPoint from, TrackPoint to)
    {
        double dLat = ToRadians(to.Latitude - from.Latitude);
        double dLon = ToRadians(to.Longitude - from.Longitude);

        double a = Math.Pow(Math.Sin(dLat / 2), 2)
            + Math.Cos(ToRadians(from.Latitude)) * Math.Cos(ToRadians(to.Latitude))
            * Math.Pow(Math.Sin(dLon / 2), 2);

        return 2 * EarthRadiusKm * Math.Asin(Math.Sqrt(a));
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;

    private static double CalculateElevationGain(IReadOnlyList<TrackPoint> points)
    {
        double gain = 0;
        double? reference = null;

        foreach (double elevation in points.Where(p => p.Elevation.HasValue).Select(p => p.Elevation!.Value))
        {
            if (reference == null)
            {
                reference = elevation;
                continue;
            }

            double difference = elevation - reference.Value;

            if (difference >= ElevationNoiseThresholdM)
            {
                gain += difference;
                reference = elevation;
            }
            else if (difference <= -ElevationNoiseThresholdM)
            {
                reference = elevation;
            }
        }

        return gain;
    }

    private static IReadOnlyList<TrackPoint> Downsample(List<TrackPoint> points, int maxPoints)
    {
        if (points.Count <= maxPoints)
        {
            return points;
        }

        double step = (points.Count - 1) / (double)(maxPoints - 1);

        return Enumerable.Range(0, maxPoints)
            .Select(i => points[(int)Math.Round(i * step)])
            .ToList();
    }
}