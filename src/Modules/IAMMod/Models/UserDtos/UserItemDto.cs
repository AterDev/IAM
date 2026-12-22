namespace IAMMod.Models.UserDtos;

using IAMMod.Models.OrganizationDtos;
using IAMMod.Models.RoleDtos;

/// <summary>
/// User item DTO for list display
/// </summary>
public class UserItemDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? Description { get; set; }
    public string? Position { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public bool LockoutEnabled { get; set; }
    /// <summary>
    /// Account is currently locked when this timestamp is in the future.
    /// </summary>
    public DateTimeOffset? LockoutEnd { get; set; }
    public DateTimeOffset CreatedTime { get; set; }
    public List<RoleItemDto> Roles { get; set; } = [];
    public List<OrganizationItemDto> Organizations { get; set; } = [];

    public static UserItemDto FromEntity(User user) => new()
    {
        Id = user.Id,
        UserName = user.UserName,
        DisplayName = user.DisplayName,
        Description = user.Description,
        Position = user.Position,
        Email = user.Email,
        PhoneNumber = user.PhoneNumber,
        LockoutEnabled = user.LockoutEnabled,
        LockoutEnd = user.LockoutEnd,
        CreatedTime = user.CreatedTime,
        Roles = user.UserRoles.Where(item => item.Role is not null).Select(item => RoleItemDto.FromEntity(item.Role)).ToList(),
        Organizations = user.OrganizationUsers.Where(item => item.Organization is not null).Select(item => OrganizationItemDto.FromEntity(item.Organization)).ToList(),
    };
}
