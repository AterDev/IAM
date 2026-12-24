namespace Entity.IAMMod;

/// <summary>
/// OAuth 2.0 consent prompt types
/// </summary>
public enum ConsentType
{
    /// <summary>
    /// Explicit consent every time
    /// </summary>
    Explicit,

    /// <summary>
    /// Implicit consent (no user interaction required)
    /// </summary>
    Implicit,

    /// <summary>
    /// Systematic consent (implicit for future requests)
    /// </summary>
    Systematic,
}
