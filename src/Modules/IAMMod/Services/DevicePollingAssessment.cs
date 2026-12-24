namespace IAMMod.Services;

/// <summary>
/// Device-code polling risk evaluation result.
/// </summary>
public sealed record DevicePollingAssessment(int AttemptCount, bool IsBlocked, DateTimeOffset? BlockedUntil);
