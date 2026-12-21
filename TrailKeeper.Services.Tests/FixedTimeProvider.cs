namespace TrailKeeper.Services.Tests;

internal sealed class FixedTimeProvider : TimeProvider
{
    private DateTimeOffset now;

    public FixedTimeProvider(DateTimeOffset now)
    {
        this.now = now;
    }

    public override DateTimeOffset GetUtcNow() => now;

    public void Advance(TimeSpan duration) => now = now.Add(duration);
}