namespace IAMMod.Services;

/// <summary>
/// Failed-login sliding window counters.
/// </summary>
public sealed record LoginFailureTrackingResult(int UserFailureCount, int IpFailureCount);
