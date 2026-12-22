using System.Globalization;
using System.Text;
using System.Xml;

namespace TrailKeeper.Services.Core.Gpx;

public static class GpxWriter
{
    private const string GpxNamespace = "http://www.topografix.com/GPX/1/1";

    public static byte[] Write(string name, IEnumerable<TrackPoint> points)
    {
        var settings = new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            Indent = true
        };

        using var stream = new MemoryStream();

        // XmlWriter escapes the trail name, so user text can't break the document.
        using (XmlWriter writer = XmlWriter.Create(stream, settings))
        {
            writer.WriteStartDocument();
            writer.WriteStartElement("gpx", GpxNamespace);
            writer.WriteAttributeString("version", "1.1");
            writer.WriteAttributeString("creator", "TrailKeeper");

            writer.WriteStartElement("metadata", GpxNamespace);
            writer.WriteElementString("name", GpxNamespace, name);
            writer.WriteEndElement();

            writer.WriteStartElement("trk", GpxNamespace);
            writer.WriteElementString("name", GpxNamespace, name);
            writer.WriteStartElement("trkseg", GpxNamespace);

            foreach (TrackPoint point in points)
            {
                writer.WriteStartElement("trkpt", GpxNamespace);
                writer.WriteAttributeString("lat", point.Latitude.ToString("0.######", CultureInfo.InvariantCulture));
                writer.WriteAttributeString("lon", point.Longitude.ToString("0.######", CultureInfo.InvariantCulture));

                if (point.Elevation.HasValue)
                {
                    writer.WriteElementString("ele", GpxNamespace,
                        point.Elevation.Value.ToString("0.#", CultureInfo.InvariantCulture));
                }

                writer.WriteEndElement();
            }

            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.WriteEndDocument();
        }

        return stream.ToArray();
    }
}