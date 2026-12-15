namespace IAMMod.Services;

public sealed class ActiveDirectoryOptions
{
    public bool Enabled { get; set; }
    public bool AutoProvision { get; set; }
    public string DomainId { get; set; } = "";
    public string NetBiosName { get; set; } = "";
    public string Server { get; set; } = "";
    public bool EnableTLS { get; set; } = true;
    public int? Port { get; set; }
    internal int EffectivePort => Port ?? (EnableTLS ? 636 : 389);
    public int TimeoutSeconds { get; set; } = 5;

    public bool Available => Enabled && EffectivePort is >= 1 and <= 65535 && TimeoutSeconds is >= 1 and <= 30
        && IsDnsName(Server) && IsDnsName(DomainId)
        && NetBiosName.Length is > 0 and <= 15 && NetBiosName.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');

    internal string BaseDn => string.Join(",", DomainId.Split('.').Select(part => $"DC={part}"));

    private static bool IsDnsName(string name) => name.Contains('.') && Uri.CheckHostName(name) == UriHostNameType.Dns
        && name.Split('.').All(label => label.Length is > 0 and <= 63 && label.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'));
}
