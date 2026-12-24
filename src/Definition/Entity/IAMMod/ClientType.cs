namespace Entity.IAMMod;

/// <summary>
/// OAuth 2.0 client types
/// </summary>
public enum ClientType
{
    /// <summary>
    /// Confidential client (can securely store credentials)
    /// </summary>
    Confidential,

    /// <summary>
    /// Public client (cannot securely store credentials)
    /// </summary>
    Public,
}
