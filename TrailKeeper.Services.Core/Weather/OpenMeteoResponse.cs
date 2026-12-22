using System.Text.Json.Serialization;

namespace TrailKeeper.Services.Core.Weather;

internal sealed class OpenMeteoResponse
{
    [JsonPropertyName("daily")]
    public OpenMeteoDaily? Daily { get; init; }
}

internal sealed class OpenMeteoDaily
{
    [JsonPropertyName("time")]
    public string[] Time { get; init; } = Array.Empty<string>();

    [JsonPropertyName("weather_code")]
    public int?[]? WeatherCode { get; init; }

    [JsonPropertyName("temperature_2m_max")]
    public double?[]? TemperatureMax { get; init; }

    [JsonPropertyName("temperature_2m_min")]
    public double?[]? TemperatureMin { get; init; }

    [JsonPropertyName("precipitation_sum")]
    public double?[]? PrecipitationSum { get; init; }

    [JsonPropertyName("precipitation_probability_max")]
    public double?[]? PrecipitationProbabilityMax { get; init; }

    [JsonPropertyName("wind_speed_10m_max")]
    public double?[]? WindSpeedMax { get; init; }
}