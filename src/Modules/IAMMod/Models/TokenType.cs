namespace IAMMod.Models;

/// <summary>
/// OAuth 2.0 token types
/// </summary>
public enum TokenType
{
    /// <summary>
    /// Access token
    /// </summary>
    AccessToken,

    /// <summary>
    /// Refresh token
    /// </summary>
    RefreshToken,

    /// <summary>
    /// ID token (OpenID Connect)
    /// </summary>
    IdToken,

    /// <summary>
    /// Authorization code
    /// </summary>
    AuthorizationCode,

    /// <summary>
    /// Device code
    /// </summary>
    DeviceCode,

    /// <summary>
    /// User code
    /// </summary>
    UserCode,
}
