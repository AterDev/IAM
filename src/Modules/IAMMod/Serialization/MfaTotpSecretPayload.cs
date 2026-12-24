namespace IAMMod.Serialization;

/// <summary>Persisted TOTP secret metadata.</summary>
public sealed record MfaTotpSecretPayload(
    string Secret,
    string Issuer,
    string AccountName,
    DateTimeOffset CreatedAt);
