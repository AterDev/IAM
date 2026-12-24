namespace IAMMod.Services;

internal sealed class SlidingWindowCounter
{
    public DateTimeOffset WindowStartedAt { get; set; }

    public int Count { get; set; }
}
