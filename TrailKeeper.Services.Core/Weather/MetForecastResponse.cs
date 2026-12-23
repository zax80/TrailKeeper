using System.Text.Json.Serialization;

namespace TrailKeeper.Services.Core.Weather;

internal sealed class MetForecastResponse
{
    [JsonPropertyName("properties")]
    public MetProperties? Properties { get; init; }
}

internal sealed class MetProperties
{
    [JsonPropertyName("timeseries")]
    public List<MetTimeStep> TimeSeries { get; init; } = new();
}

internal sealed class MetTimeStep
{
    [JsonPropertyName("time")]
    public DateTimeOffset Time { get; init; }

    [JsonPropertyName("data")]
    public MetStepData? Data { get; init; }
}

internal sealed class MetStepData
{
    [JsonPropertyName("instant")]
    public MetInstant? Instant { get; init; }

    [JsonPropertyName("next_1_hours")]
    public MetPeriod? Next1Hours { get; init; }

    [JsonPropertyName("next_6_hours")]
    public MetPeriod? Next6Hours { get; init; }

    [JsonPropertyName("next_12_hours")]
    public MetPeriod? Next12Hours { get; init; }
}

internal sealed class MetInstant
{
    [JsonPropertyName("details")]
    public MetInstantDetails? Details { get; init; }
}

internal sealed class MetInstantDetails
{
    [JsonPropertyName("air_temperature")]
    public double? AirTemperature { get; init; }

    [JsonPropertyName("wind_speed")]
    public double? WindSpeed { get; init; }
}

internal sealed class MetPeriod
{
    [JsonPropertyName("summary")]
    public MetSummary? Summary { get; init; }

    [JsonPropertyName("details")]
    public MetPeriodDetails? Details { get; init; }
}

internal sealed class MetSummary
{
    [JsonPropertyName("symbol_code")]
    public string? SymbolCode { get; init; }
}

internal sealed class MetPeriodDetails
{
    [JsonPropertyName("precipitation_amount")]
    public double? PrecipitationAmount { get; init; }
}