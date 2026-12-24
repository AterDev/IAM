namespace IAMMod.Services;

/// <summary>
/// Login anomaly evaluation result.
/// </summary>
public sealed record LoginRiskAssessment(
    bool HasKnownIp,
    bool HasKnownUserAgent,
    bool RequiresStepUp,
    string? LastKnownIpAddress,
    string? LastKnownUserAgent);
