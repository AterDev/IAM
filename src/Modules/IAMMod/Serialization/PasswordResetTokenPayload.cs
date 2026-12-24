namespace IAMMod.Serialization;

/// <summary>Persisted password-reset token metadata.</summary>
public sealed record PasswordResetTokenPayload(
    string Hash,
    string Salt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? ConsumedAt,
    string? SecurityStamp);
