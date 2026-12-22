namespace Entity.IAMMod;

/// <summary>
/// Organization user relationship entity
/// </summary>
public class OrganizationUser : EntityBase
{
    /// <summary>
    /// Organization ID
    /// </summary>
    public Guid OrganizationId { get; set; }

    /// <summary>
    /// User ID
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Is primary organization
    /// </summary>
    public bool IsPrimary { get; set; }

    /// <summary>Only directory-created memberships follow subsequent AD moves.</summary>
    public bool IsAdSynced { get; set; }

    /// <summary>
    /// Organization navigation
    /// </summary>
    public Organization Organization { get; set; } = null!;

    /// <summary>
    /// User navigation
    /// </summary>
    public User User { get; set; } = null!;
}
