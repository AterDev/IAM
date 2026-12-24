namespace IAMMod.Models;

/// <summary>
/// OAuth 2.0 grant types
/// </summary>
public enum GrantType
{
    /// <summary>
    /// Authorization code grant type
    /// </summary>
    AuthorizationCode,

    /// <summary>
    /// Refresh token grant type
    /// </summary>
    RefreshToken,

    /// <summary>
    /// Client credentials grant type
    /// </summary>
    ClientCredentials,

    /// <summary>
    /// Resource owner password credentials grant type
    /// </summary>
    Password,

    /// <summary>
    /// Device code grant type (RFC 8628)
    /// </summary>
    DeviceCode,
}
