namespace IAMMod.Models;

/// <summary>
/// OAuth 2.0 authorization types
/// </summary>
public enum AuthorizationType
{
    /// <summary>
    /// Authorization code flow
    /// </summary>
    Code,

    /// <summary>
    /// Client credentials flow
    /// </summary>
    ClientCredentials,

    /// <summary>
    /// Password flow
    /// </summary>
    Password,

    /// <summary>
    /// Device code flow
    /// </summary>
    DeviceCode,
}
