namespace IAMMod.Models;

/// <summary>
/// OAuth 2.0 response types
/// </summary>
public enum ResponseType
{
    /// <summary>
    /// Authorization code flow
    /// </summary>
    Code,

    /// <summary>
    /// Implicit flow - access token
    /// </summary>
    Token,

    /// <summary>
    /// Implicit flow - ID token
    /// </summary>
    IdToken,
}
