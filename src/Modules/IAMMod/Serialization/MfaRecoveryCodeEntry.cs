namespace IAMMod.Serialization;

/// <summary>Hashed MFA recovery-code metadata.</summary>
public sealed class MfaRecoveryCodeEntry
{
    public MfaRecoveryCodeEntry()
    {
    }

    public MfaRecoveryCodeEntry(string hash, string salt, DateTimeOffset? usedAt, string suffix)
    {
        Hash = hash;
        Salt = salt;
        UsedAt = usedAt;
        Suffix = suffix;
    }

    public string Hash { get; set; } = string.Empty;

    public string Salt { get; set; } = string.Empty;

    public DateTimeOffset? UsedAt { get; set; }

    public string Suffix { get; set; } = string.Empty;
}
