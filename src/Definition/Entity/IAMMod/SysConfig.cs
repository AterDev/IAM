namespace Entity.IAMMod;

/// <summary>System configuration value grouped by category.</summary>
public class SysConfig : EntityBase
{
    /// <summary>Unique configuration category.</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>Configuration payload serialized as JSON.</summary>
    public string Value { get; set; } = "{}";
}
