using IAMMod.Managers;
using IAMMod.Models.PermissionDtos;

namespace ApiService.Endpoints;

public sealed class PermissionsEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var authenticated = MapGroup(endpoints, "/api/Permissions", "Permissions").RequireAuthorization();
        authenticated.MapGet("/user-permissions", GetMine).WithName("Permissions_GetUserPermissions");
        var group = authenticated.MapGroup("").RequireAuthorization(WebConst.AdminUser);
        group.MapPost("/filter", GetPage).WithName("Permissions_GetPermissions");
        group.MapPost("/tree", GetTree).WithName("Permissions_GetPermissionTree");
        group.MapGet("/{id:guid}", GetDetail).WithName("Permissions_GetDetail");
        group.MapPost("", Create).WithName("Permissions_Create");
        group.MapPut("/{id:guid}", Update).WithName("Permissions_Update");
        group.MapDelete("/{id:guid}", Delete).WithName("Permissions_Delete");
    }

    private static Task<PageList<PermissionItemDto>> GetPage(PermissionFilterDto filter, PermissionManager manager) => manager.GetPageAsync(filter);
    private static Task<List<PermissionTreeNodeDto>> GetTree(PermissionFilterDto filter, PermissionManager manager) => manager.GetTreeAsync(filter);
    private static async Task<ApiResult<List<UserPermissionDto>>> GetMine(PermissionManager manager, IUserContext user) => user.UserId == Guid.Empty ? TypedResults.Unauthorized() : await manager.GetCurrentUserPermissionsAsync(user.UserId);
    private static async Task<ApiResult<PermissionDetailDto>> GetDetail(Guid id, PermissionManager manager, Localizer localizer) => (await manager.GetDetailAsync(id)) is { } x ? x : NotFound(localizer.Get(Localizer.PermissionNotFound));
    private static async Task<ApiResult<PermissionDetailDto>> Create(PermissionUpsertDto dto, PermissionManager manager, Localizer localizer) => (await manager.AddAsync(dto)) is { } x
        ? TypedResults.Created($"/api/Permissions/{x.Id}", x)
        : Problem(localizer.Get(Localizer.IAM_ApiSavedDetailsUnavailable, localizer.Get(Localizer.IAM_ApiPermissionName)));
    private static async Task<ApiResult<PermissionDetailDto>> Update(Guid id, PermissionUpsertDto dto, PermissionManager manager, Localizer localizer) => (await manager.UpdateAsync(id, dto)) is { } x
        ? x
        : NotFound(localizer.Get(Localizer.IAM_ApiUpdateEntityNotFound, localizer.Get(Localizer.IAM_ApiPermissionName)));
    private static async Task<ApiResult<bool>> Delete(Guid id, PermissionManager manager, Localizer localizer) => await manager.DeleteAsync(id)
        ? TypedResults.NoContent()
        : NotFound(localizer.Get(Localizer.IAM_ApiEntityAlreadyDeleted, localizer.Get(Localizer.IAM_ApiPermissionName)));
}
