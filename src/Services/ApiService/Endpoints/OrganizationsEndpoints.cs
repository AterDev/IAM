using IAMMod.Managers;
using IAMMod.Models.OrganizationDtos;

namespace ApiService.Endpoints;

public sealed class OrganizationsEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = MapGroup(endpoints, "/api/Organizations", "Organizations", WebConst.AdminUser);
        group.MapPost("/filter", GetPage).WithName("Organizations_GetOrganizations");
        group.MapPost("/tree", GetTree).WithName("Organizations_GetTree");
        group.MapGet("/{id:guid}", GetDetail).WithName("Organizations_GetDetail");
        group.MapPost("", Create).WithName("Organizations_CreateOrganization");
        group.MapPut("/{id:guid}", Update).WithName("Organizations_UpdateOrganization");
        group.MapDelete("/{id:guid}", Delete).WithName("Organizations_DeleteOrganization");
        group.MapPost("/{id:guid}/users", AddUsers).WithName("Organizations_AddUsers");
        group.MapDelete("/{id:guid}/users", RemoveUsers).WithName("Organizations_RemoveUsers");
    }

    private static Task<PageList<OrganizationItemDto>> GetPage(OrganizationFilterDto filter, OrganizationManager manager) => manager.GetPageAsync(filter);
    private static Task<List<OrganizationTreeDto>> GetTree(Guid? parentId, OrganizationManager manager) => manager.GetTreeAsync(parentId);
    private static async Task<ApiResult<OrganizationDetailDto>> GetDetail(Guid id, OrganizationManager manager, Localizer localizer) => (await manager.GetDetailAsync(id)) is { } x ? x : NotFound(localizer.Get(Localizer.OrganizationNotFound));
    private static async Task<ApiResult<OrganizationDetailDto>> Create(OrganizationAddDto dto, OrganizationManager manager, Localizer localizer) => (await manager.AddAsync(dto)) is { } x
        ? TypedResults.Created($"/api/Organizations/{x.Id}", x)
        : Problem(localizer.Get(Localizer.IAM_ApiSavedDetailsUnavailable, localizer.Get(Localizer.IAM_ApiOrganizationName)));
    private static async Task<ApiResult<OrganizationDetailDto>> Update(Guid id, OrganizationUpdateDto dto, OrganizationManager manager, Localizer localizer) => (await manager.UpdateAsync(id, dto)) is { } x
        ? x
        : NotFound(localizer.Get(Localizer.IAM_ApiUpdateEntityNotFound, localizer.Get(Localizer.IAM_ApiOrganizationName)));
    private static async Task<ApiResult<bool>> Delete(Guid id, bool hardDelete, OrganizationManager manager, Localizer localizer) => await manager.DeleteAsync(id, !hardDelete)
        ? TypedResults.NoContent()
        : NotFound(localizer.Get(Localizer.IAM_ApiEntityAlreadyDeleted, localizer.Get(Localizer.IAM_ApiOrganizationName)));
    private static async Task<ApiResult<bool>> AddUsers(Guid id, List<Guid> userIds, OrganizationManager manager, Localizer localizer) => await manager.AddUsersAsync(id, userIds)
        ? TypedResults.NoContent()
        : BadRequest(localizer.Get(Localizer.IAM_ApiOrganizationMembersAlreadyAssigned));
    private static async Task<ApiResult<bool>> RemoveUsers(Guid id, List<Guid> userIds, OrganizationManager manager, Localizer localizer) => await manager.RemoveUsersAsync(id, userIds)
        ? TypedResults.NoContent()
        : BadRequest(localizer.Get(Localizer.IAM_ApiOrganizationMembersNotAssigned));
}
