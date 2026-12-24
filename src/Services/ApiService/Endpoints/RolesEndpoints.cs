using IAMMod.Managers;
using IAMMod.Models.PermissionDtos;
using IAMMod.Models.RoleDtos;

namespace ApiService.Endpoints;

public sealed class RolesEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = MapGroup(endpoints, "/api/Roles", "Roles", WebConst.AdminUser);
        group.MapPost("/filter", GetPage).WithName("Roles_GetRoles");
        group.MapGet("/all", GetAll).WithName("Roles_GetAllRoles");
        group.MapGet("/name/{name}", GetByName).WithName("Roles_GetByName");
        group.MapGet("/{id:guid}", GetDetail).WithName("Roles_GetDetail");
        group.MapPost("", Create).WithName("Roles_CreateRole");
        group.MapPut("/{id:guid}", Update).WithName("Roles_UpdateRole");
        group.MapDelete("/{id:guid}", Delete).WithName("Roles_DeleteRole");
        group.MapPost("/{id:guid}/permissions", GrantPermissions).WithName("Roles_GrantPermissions");
        group.MapGet("/{id:guid}/permissions", GetPermissions).WithName("Roles_GetPermissions");
        group.MapPost("/{id:guid}/permission-tree", GetPermissionTree).WithName("Roles_GetPermissionTree");
    }

    private static Task<PageList<RoleItemDto>> GetPage(RoleFilterDto filter, RoleManager manager) => manager.GetPageAsync(filter);
    private static Task<List<RoleItemDto>> GetAll(RoleManager manager) => manager.GetAllAsync();
    private static async Task<ApiResult<RoleDetailDto>> GetDetail(Guid id, RoleManager manager, Localizer localizer) => (await manager.GetDetailAsync(id)) is { } x ? x : NotFound(localizer.Get(Localizer.RoleNotFound));
    private static async Task<ApiResult<RoleDetailDto>> GetByName(string name, RoleManager manager, Localizer localizer) => (await manager.GetByNameAsync(name)) is { } x ? x : NotFound(localizer.Get(Localizer.RoleNotFound));
    private static async Task<ApiResult<RoleDetailDto>> Create(RoleAddDto dto, RoleManager manager, Localizer localizer) => (await manager.AddAsync(dto)) is { } x
        ? TypedResults.Created($"/api/Roles/{x.Id}", x)
        : Problem(localizer.Get(Localizer.IAM_ApiSavedDetailsUnavailable, localizer.Get(Localizer.IAM_ApiRoleName)));
    private static async Task<ApiResult<RoleDetailDto>> Update(Guid id, RoleUpdateDto dto, RoleManager manager, Localizer localizer) => (await manager.UpdateAsync(id, dto)) is { } x
        ? x
        : NotFound(localizer.Get(Localizer.IAM_ApiUpdateEntityNotFound, localizer.Get(Localizer.IAM_ApiRoleName)));
    private static async Task<ApiResult<bool>> Delete(Guid id, bool hardDelete, RoleManager manager, Localizer localizer) => await manager.DeleteAsync(id, !hardDelete)
        ? TypedResults.NoContent()
        : NotFound(localizer.Get(Localizer.IAM_ApiEntityAlreadyDeleted, localizer.Get(Localizer.IAM_ApiRoleName)));
    private static async Task<ApiResult<bool>> GrantPermissions(Guid id, RoleGrantPermissionDto dto, PermissionManager manager, HttpContext context, Localizer localizer) => await manager.GrantRolePermissionsAsync(id, dto, context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString())
        ? TypedResults.Ok()
        : BadRequest(localizer.Get(Localizer.IAM_ApiRolePermissionsNotChanged));
    private static Task<List<string>> GetPermissions(Guid id, PermissionManager manager) => manager.GetRolePermissionCodesAsync(id);
    private static Task<List<PermissionTreeNodeDto>> GetPermissionTree(Guid id, PermissionFilterDto filter, PermissionManager manager) => manager.GetRolePermissionTreeAsync(id, filter);
}
