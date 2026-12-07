using TrailKeeper.Services.Core.Gpx;

namespace TrailKeeper.Services.Tests;

public class GpxParserTests
{
    private readonly GpxParser parser = new();

    [Fact]
    public void Parse_ReturnsPointsDistanceAndElevationGain()
    {
        using var stream = GpxSamples.ToStream(GpxSamples.ValidRoute());

        var track = parser.Parse(stream);

        Assert.Equal(3, track.Points.Count);
        Assert.InRange(track.DistanceKm, 2.20m, 2.25m);
        Assert.Equal(30, track.ElevationGainM);
    }

    [Fact]
    public void Parse_CountsOnlyClimbsAboveTheNoiseThreshold()
    {
        string xml = GpxSamples.Create(
            (42.000, 23.0, 1000),
            (42.001, 23.0, 1001),
            (42.002, 23.0, 1002),
            (42.003, 23.0, 1001));

        using var stream = GpxSamples.ToStream(xml);

        Assert.Equal(0, parser.Parse(stream).ElevationGainM);
    }

    [Fact]
    public void Parse_CountsEachClimbAfterADescent()
    {
        string xml = GpxSamples.Create(
            (42.000, 23.0, 1000),
            (42.001, 23.0, 1010),
            (42.002, 23.0, 1005),
            (42.003, 23.0, 1020));

        using var stream = GpxSamples.ToStream(xml);

        Assert.Equal(25, parser.Parse(stream).ElevationGainM);
    }

    [Fact]
    public void Parse_AcceptsTracksWithoutElevation()
    {
        string xml = GpxSamples.Create((42.00, 23.0, null), (42.01, 23.0, null));

        using var stream = GpxSamples.ToStream(xml);

        var track = parser.Parse(stream);

        Assert.Equal(0, track.ElevationGainM);
        Assert.All(track.Points, p => Assert.Null(p.Elevation));
    }

    [Fact]
    public void Parse_WorksWithOtherGpxNamespaceVersions()
    {
        const string xml = "<gpx xmlns=\"http://www.topografix.com/GPX/1/0\"><trk><trkseg>" +
            "<trkpt lat=\"42.0\" lon=\"23.0\"><ele>10</ele></trkpt>" +
            "<trkpt lat=\"42.1\" lon=\"23.0\"><ele>20</ele></trkpt>" +
            "</trkseg></trk></gpx>";

        using var stream = GpxSamples.ToStream(xml);

        Assert.Equal(2, parser.Parse(stream).Points.Count);
    }

    [Fact]
    public void Parse_ReducesVeryLongTracksButKeepsTheEnds()
    {
        var points = Enumerable.Range(0, 3000)
            .Select(i => (Lat: 42.0 + i * 0.0001, Lon: 23.0, Ele: (double?)1000))
            .ToArray();

        using var stream = GpxSamples.ToStream(GpxSamples.Create(points));

        var track = parser.Parse(stream);

        Assert.InRange(track.Points.Count, 2, 1500);
        Assert.Equal(42.0, track.Points[0].Latitude, 6);
        Assert.Equal(42.0 + 2999 * 0.0001, track.Points[^1].Latitude, 6);
        Assert.InRange(track.DistanceKm, 33m, 34m);
    }

    [Fact]
    public void Parse_ThrowsForTextThatIsNotXml()
    {
        using var stream = GpxSamples.ToStream("this is not xml");

        Assert.Throws<InvalidGpxException>(() => parser.Parse(stream));
    }

    [Fact]
    public void Parse_ThrowsWhenTheTrackHasFewerThanTwoPoints()
    {
        using var stream = GpxSamples.ToStream(GpxSamples.Create((42.0, 23.0, 1000)));

        Assert.Throws<InvalidGpxException>(() => parser.Parse(stream));
    }

    [Theory]
    [InlineData(95, 23)]
    [InlineData(-91, 23)]
    [InlineData(42, 181)]
    [InlineData(42, -181)]
    public void Parse_ThrowsForCoordinatesOutsideTheValidRange(double lat, double lon)
    {
        string xml = GpxSamples.Create((lat, lon, 100), (42.0, 23.0, 100));

        using var stream = GpxSamples.ToStream(xml);

        Assert.Throws<InvalidGpxException>(() => parser.Parse(stream));
    }

    [Fact]
    public void Parse_ThrowsForMissingOrNonNumericCoordinates()
    {
        const string xml = "<gpx><trk><trkseg>" +
            "<trkpt lat=\"abc\" lon=\"23.0\"></trkpt>" +
            "<trkpt lat=\"42.0\" lon=\"23.0\"></trkpt>" +
            "</trkseg></trk></gpx>";

        using var stream = GpxSamples.ToStream(xml);

        Assert.Throws<InvalidGpxException>(() => parser.Parse(stream));
    }

    [Fact]
    public void Parse_RejectsDocumentsWithDtdsToPreventEntityAttacks()
    {
        const string xml = "<?xml version=\"1.0\"?><!DOCTYPE gpx [<!ENTITY x \"boom\">]>" +
            "<gpx><trk><trkseg>" +
            "<trkpt lat=\"42.0\" lon=\"23.0\"></trkpt>" +
            "<trkpt lat=\"42.1\" lon=\"23.0\"></trkpt>" +
            "</trkseg></trk></gpx>";

        using var stream = GpxSamples.ToStream(xml);

        Assert.Throws<InvalidGpxException>(() => parser.Parse(stream));
    }
}