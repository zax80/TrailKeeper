using System.Globalization;
using System.Text;
using System.Xml.Linq;
using TrailKeeper.Services.Core.Gpx;

namespace TrailKeeper.Services.Tests;

public class GpxWriterTests
{
    [Fact]
    public void Write_EscapesTheTrailName()
    {
        byte[] content = GpxWriter.Write("Musala <script> & \"friends\"", new[]
        {
            new TrackPoint(42.0, 23.0, 1000),
            new TrackPoint(42.1, 23.0, 1100)
        });

        XDocument document = XDocument.Parse(Encoding.UTF8.GetString(content));
        XNamespace gpx = "http://www.topografix.com/GPX/1/1";

        Assert.Equal("Musala <script> & \"friends\"", document.Root!.Element(gpx + "trk")!.Element(gpx + "name")!.Value);
    }

    [Fact]
    public void Write_UsesInvariantNumbersAndSkipsMissingElevation()
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        byte[] content;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("bg-BG");
            content = GpxWriter.Write("Test", new[]
            {
                new TrackPoint(42.123456, 23.5, null),
                new TrackPoint(42.2, 23.6, 1234.5)
            });
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }

        string xml = Encoding.UTF8.GetString(content);

        Assert.Contains("lat=\"42.123456\"", xml);
        Assert.Contains("<ele>1234.5</ele>", xml);
        Assert.Single(XDocument.Parse(xml).Descendants().Where(e => e.Name.LocalName == "ele"));
    }
}