namespace AppHost;

/// <summary>
/// Stores Aspire configuration settings parsed from appsettings.
/// </summary>
public class AspireSetting
{
    public string CacheType { get; set; } = "Hybrid";
    public string DevPassword { get; set; } =
        "IAM_Dev@" + DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy");

    /// <summary>
    /// message queue, default nats
    /// </summary>
    public bool EnableNats { get; set; }
    public bool EnableQdrant { get; set; }
    public int DbPort { get; set; } = 15432;
    public int CachePort { get; set; } = 16379;
}
