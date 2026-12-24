namespace IAMMod.Models;

/// <summary>
/// OAuth 2.0 authorization status
/// </summary>
public enum AuthorizationStatus
{
    /// <summary>
    /// Authorization is valid
    /// </summary>
    Valid,

    /// <summary>
    /// Authorization has been revoked
    /// </summary>
    Revoked,

    /// <summary>
    /// Authorization is pending
    /// </summary>
    Pending,

    /// <summary>
    /// Authorization has been authorized
    /// </summary>
    Authorized,

    /// <summary>
    /// Authorization was denied
    /// </summary>
    Denied,
}
