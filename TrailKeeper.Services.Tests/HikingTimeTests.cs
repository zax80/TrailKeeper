using TrailKeeper.Services.Core;

namespace TrailKeeper.Services.Tests;

public class HikingTimeTests
{
    [Theory]
    [InlineData(10, 0, 2.0)]        // flat: 10 km at 5 km/h
    [InlineData(10, 600, 3.0)]      // plus one hour for 600 m of ascent
    [InlineData(12.5, 1300, 4.67)]  // 2.5 h + 2.17 h = 4 h 40 min
    [InlineData(0, 500, 0)]         // no distance, no estimate
    [InlineData(5, -100, 1.0)]      // negative ascent is ignored
    public void EstimateHours_AppliesNaismithsRule(double lengthKm, int elevationGainM, double expectedHours)
    {
        decimal hours = HikingTime.EstimateHours((decimal)lengthKm, elevationGainM);

        Assert.Equal((decimal)expectedHours, hours, 2);
    }

    [Fact]
    public void EstimateHours_RoundsToFiveMinutes()
    {
        // 7 km and 250 m: 1.4 h + 0.4167 h = 1.8167 h = 109 min, rounded to 110 min.
        decimal hours = HikingTime.EstimateHours(7m, 250);

        Assert.Equal(110, (int)Math.Round(hours * 60));
    }
}