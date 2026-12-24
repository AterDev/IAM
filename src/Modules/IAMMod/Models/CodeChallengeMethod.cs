namespace IAMMod.Models;

/// <summary>
/// PKCE code challenge methods
/// </summary>
public enum CodeChallengeMethod
{
    /// <summary>
    /// Plain text (not recommended for production)
    /// </summary>
    Plain,

    /// <summary>
    /// SHA-256 hash
    /// </summary>
    S256,
}
