namespace IAMMod.Models.UserDtos;

/// <summary>Roles to append to multiple users.</summary>
public class UserRoleAssignmentDto
{
    [Required]
    public List<Guid> UserIds { get; set; } = [];
    [Required]
    public List<Guid> RoleIds { get; set; } = [];
}
