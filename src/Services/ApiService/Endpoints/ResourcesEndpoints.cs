using IAMMod.Managers;
using IAMMod.Models.ResourceDtos;

namespace ApiService.Endpoints;

public sealed class ResourcesEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = MapGroup(endpoints, "/api/Resources", "Resources", WebConst.AdminUser);
        group.MapGet("/all", GetAll).WithName("Resources_GetAll");
        group.MapPost("/filter", GetPage).WithName("Resources_GetResources");
        group.MapGet("/{id:guid}", GetDetail).WithName("Resources_GetDetail");
        group.MapPost("", Create).WithName("Resources_CreateResource");
        group.MapPut("/{id:guid}", Update).WithName("Resources_UpdateResource");
        group.MapDelete("/{id:guid}", Delete).WithName("Resources_DeleteResource");
    }

    private static Task<List<ResourceItemDto>> GetAll(ResourceManager manager) => manager.GetAllAsync();
    private static Task<PageList<ResourceItemDto>> GetPage(ResourceFilterDto filter, ResourceManager manager) => manager.GetPageAsync(filter);
    private static async Task<ApiResult<ResourceDetailDto>> GetDetail(Guid id, ResourceManager manager, Localizer localizer) => (await manager.GetDetailAsync(id)) is { } x ? x : NotFound(localizer.Get(Localizer.ResourceNotFound));
    private static async Task<ApiResult<ResourceDetailDto>> Create(ResourceAddDto dto, ResourceManager manager, Localizer localizer) => (await manager.AddAsync(dto)) is { } x
        ? TypedResults.Created($"/api/Resources/{x.Id}", x)
        : Problem(localizer.Get(Localizer.IAM_ApiSavedDetailsUnavailable, localizer.Get(Localizer.IAM_ApiResourceName)));
    private static async Task<ApiResult<ResourceDetailDto>> Update(Guid id, ResourceUpdateDto dto, ResourceManager manager, Localizer localizer) => (await manager.UpdateAsync(id, dto)) is { } x
        ? x
        : NotFound(localizer.Get(Localizer.IAM_ApiUpdateEntityNotFound, localizer.Get(Localizer.IAM_ApiResourceName)));
    private static async Task<ApiResult<bool>> Delete(Guid id, ResourceManager manager, Localizer localizer) => await manager.DeleteAsync(id)
        ? TypedResults.NoContent()
        : NotFound(localizer.Get(Localizer.IAM_ApiEntityAlreadyDeleted, localizer.Get(Localizer.IAM_ApiResourceName)));
}
