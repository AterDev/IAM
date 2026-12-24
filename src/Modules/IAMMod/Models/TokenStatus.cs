namespace IAMMod.Models;

/// <summary>
/// OAuth 2.0 token status
/// </summary>
public enum TokenStatus
{
    /// <summary>
    /// Token is valid
    /// </summary>
    Valid,

    /// <summary>
    /// Token has been revoked
    /// </summary>
    Revoked,

    /// <summary>
    /// Token has been redeemed
    /// </summary>
    Redeemed,

    /// <summary>
    /// Token is pending
    /// </summary>
    Pending,

    /// <summary>
    /// Token was denied
    /// </summary>
    Denied,
}
