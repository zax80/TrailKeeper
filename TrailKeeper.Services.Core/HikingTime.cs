namespace TrailKeeper.Services.Core;

/// <summary>
/// Naismith's rule: one hour for every 5 km of distance plus one hour for every 600 m of ascent,
/// for a fit hiker without breaks.
/// </summary>
public static class HikingTime
{
    private const decimal KilometresPerHour = 5m;
    private const decimal AscentMetresPerHour = 600m;

    public static decimal EstimateHours(decimal lengthKm, int elevationGainM)
    {
        if (lengthKm <= 0)
        {
            return 0;
        }

        decimal hours = lengthKm / KilometresPerHour + Math.Max(elevationGainM, 0) / AscentMetresPerHour;

        // Rounded to five minutes: more precision would suggest an accuracy the rule doesn't have.
        return Math.Round(hours * 12, MidpointRounding.AwayFromZero) / 12;
    }
}