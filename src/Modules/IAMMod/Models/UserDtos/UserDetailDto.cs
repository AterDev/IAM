namespace IAMMod.Models.UserDtos;

using IAMMod.Models.OrganizationDtos;
using IAMMod.Models.RoleDtos;

/// <summary>
/// User detail DTO
/// </summary>
public class UserDetailDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? Description { get; set; }
    public string? Position { get; set; }
    public string? Email { get; set; }
    public bool EmailConfirmed { get; set; }
    public string? PhoneNumber { get; set; }
    public bool PhoneNumberConfirmed { get; set; }
    public bool IsTwoFactorEnabled { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public bool LockoutEnabled { get; set; }
    public int AccessFailedCount { get; set; }
    public DateTimeOffset CreatedTime { get; set; }
    public DateTimeOffset UpdatedTime { get; set; }
    public List<RoleItemDto> Roles { get; set; } = [];
    public List<OrganizationItemDto> Organizations { get; set; } = [];

    public static UserDetailDto FromEntity(User user) => new()
    {
        Id = user.Id,
        UserName = user.UserName,
        DisplayName = user.DisplayName,
        Description = user.Description,
        Position = user.Position,
        Email = user.Email,
        EmailConfirmed = user.EmailConfirmed,
        PhoneNumber = user.PhoneNumber,
        PhoneNumberConfirmed = user.PhoneNumberConfirmed,
        IsTwoFactorEnabled = user.IsTwoFactorEnabled,
        LockoutEnd = user.LockoutEnd,
        LockoutEnabled = user.LockoutEnabled,
        AccessFailedCount = user.AccessFailedCount,
        CreatedTime = user.CreatedTime,
        UpdatedTime = user.UpdatedTime,
        Roles = user.UserRoles.Where(item => item.Role is not null).Select(item => RoleItemDto.FromEntity(item.Role)).ToList(),
        Organizations = user.OrganizationUsers.Where(item => item.Organization is not null).Select(item => OrganizationItemDto.FromEntity(item.Organization)).ToList(),
    };
}
