namespace TrailKeeper.Services.Core.Weather;

public static class MetSymbols
{
    public static (string Description, string Icon) Describe(string? symbolCode)
    {
        if (string.IsNullOrWhiteSpace(symbolCode))
        {
            return ("Unknown", "❔");
        }

        // The suffix (_day, _night, _polartwilight) only says when the period is.
        string code = symbolCode.Split('_')[0];

        if (code.Contains("thunder"))
        {
            return ("Thunderstorm", "⛈️");
        }

        string? precipitation = code.Contains("sleet") ? "sleet"
            : code.Contains("snow") ? "snow"
            : code.Contains("rain") ? "rain"
            : null;

        if (precipitation != null)
        {
            bool showers = code.Contains("showers");
            string intensity = code.StartsWith("light") ? "light " : code.StartsWith("heavy") ? "heavy " : string.Empty;
            string text = intensity + precipitation + (showers ? " showers" : string.Empty);
            string icon = precipitation == "rain" ? (showers ? "🌦️" : "🌧️") : "🌨️";

            return (char.ToUpperInvariant(text[0]) + text[1..], icon);
        }

        return code switch
        {
            "clearsky" => ("Clear sky", "☀️"),
            "fair" => ("Mainly clear", "🌤️"),
            "partlycloudy" => ("Partly cloudy", "⛅"),
            "cloudy" => ("Overcast", "☁️"),
            "fog" => ("Fog", "🌫️"),
            _ => ("Unknown", "❔")
        };
    }
}