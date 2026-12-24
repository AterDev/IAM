using IAMMod.Managers;
using IAMMod.Models.UserDtos;

namespace ApiService.Endpoints;

public sealed class UsersEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = MapGroup(endpoints, "/api/Users", "Users", WebConst.AdminUser);
        group.MapPost("/filter", GetPage).WithName("Users_GetUsers");
        group.MapGet("/username/{username}", GetByName).WithName("Users_GetByUserName");
        group.MapGet("/{id:guid}", GetDetail).WithName("Users_GetDetail");
        group.MapPost("", Create).WithName("Users_CreateUser");
        group.MapPut("/{id:guid}", Update).WithName("Users_UpdateUser");
        group.MapPatch("/{id:guid}/status", UpdateStatus).WithName("Users_UpdateStatus");
        group.MapDelete("/{id:guid}", Delete).WithName("Users_DeleteUser");
        group.MapPost("/{id:guid}/password", ChangePassword).WithName("Users_ChangePassword");
        group.MapPost("/{id:guid}/roles", AssignRoles).WithName("Users_AssignRoles");
        group.MapPost("/roles", AssignRolesToUsers).WithName("Users_AssignRolesToUsers");
    }
    private static Task<PageList<UserItemDto>> GetPage(UserFilterDto filter, UserManager manager) => manager.GetPageAsync(filter);
    private static async Task<ApiResult<UserDetailDto>> GetDetail(Guid id, UserManager manager, Localizer localizer) => (await manager.GetDetailAsync(id)) is { } x ? x : NotFound(localizer.Get(Localizer.IAM_UserNotFound));
    private static async Task<ApiResult<UserDetailDto>> GetByName(string username, UserManager manager, Localizer localizer) => (await manager.GetByUserNameAsync(username)) is { } x ? x : NotFound(localizer.Get(Localizer.IAM_UserNotFound));
    private static async Task<ApiResult<UserDetailDto>> Create(UserAddDto dto, UserManager manager, Localizer localizer) => (await manager.AddAsync(dto)) is { } x
        ? TypedResults.Created($"/api/Users/{x.Id}", x)
        : Problem(localizer.Get(Localizer.IAM_ApiSavedDetailsUnavailable, localizer.Get(Localizer.IAM_ApiUserName)));
    private static async Task<ApiResult<UserDetailDto>> Update(Guid id, UserUpdateDto dto, UserManager manager, Localizer localizer) => (await manager.UpdateAsync(id, dto)) is { } x
        ? x
        : NotFound(localizer.Get(Localizer.IAM_ApiUpdateEntityNotFound, localizer.Get(Localizer.IAM_ApiUserName)));
    private static async Task<ApiResult<bool>> UpdateStatus(Guid id, [FromBody] DateTimeOffset? lockoutEnd, UserManager manager, Localizer localizer) => await manager.SetLockoutAsync(id, lockoutEnd)
        ? TypedResults.NoContent()
        : NotFound(localizer.Get(Localizer.IAM_ApiUpdateEntityNotFound, localizer.Get(Localizer.IAM_ApiUserName)));
    private static async Task<ApiResult<bool>> Delete(Guid id, bool hardDelete, UserManager manager, Localizer localizer) => await manager.DeleteAsync(id, !hardDelete)
        ? TypedResults.NoContent()
        : NotFound(localizer.Get(Localizer.IAM_ApiEntityAlreadyDeleted, localizer.Get(Localizer.IAM_ApiUserName)));
    private static async Task<ApiResult<bool>> ChangePassword(Guid id, [FromBody] string newPassword, UserManager manager, Localizer localizer) => string.IsNullOrWhiteSpace(newPassword)
        ? BadRequest(localizer.Get(Localizer.IAM_ApiPasswordRequired))
        : await manager.ChangePasswordAsync(id, newPassword)
            ? TypedResults.NoContent()
            : BadRequest(localizer.Get(Localizer.IAM_ApiPasswordNotChanged));
    private static async Task<ApiResult<bool>> AssignRoles(Guid id, List<Guid> roleIds, UserManager manager, HttpContext context, Localizer localizer) => await manager.AssignRolesAsync(id, roleIds, context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString())
        ? TypedResults.NoContent()
        : BadRequest(localizer.Get(Localizer.IAM_ApiRolesAlreadyUpToDate));
    private static async Task<ApiResult<bool>> AssignRolesToUsers(UserRoleAssignmentDto dto, UserManager manager, HttpContext context, Localizer localizer) => await manager.AssignRolesToUsersAsync(dto.UserIds, dto.RoleIds, context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString())
        ? TypedResults.NoContent()
        : BadRequest(localizer.Get(Localizer.IAM_ApiRolesAlreadyUpToDate));
}
