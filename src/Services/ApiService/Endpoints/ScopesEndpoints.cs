using IAMMod.Managers;
using IAMMod.Models.ScopeDtos;

namespace ApiService.Endpoints;

public sealed class ScopesEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = MapGroup(endpoints, "/api/Scopes", "Scopes", WebConst.AdminUser);
        group.MapPost("/filter", GetPage).WithName("Scopes_GetScopes");
        group.MapGet("/{id:guid}", GetDetail).WithName("Scopes_GetDetail");
        group.MapPost("", Create).WithName("Scopes_CreateScope");
        group.MapPut("/{id:guid}", Update).WithName("Scopes_UpdateScope");
        group.MapDelete("/{id:guid}", Delete).WithName("Scopes_DeleteScope");
    }
    private static Task<PageList<ScopeItemDto>> GetPage(ScopeFilterDto filter, ScopeManager manager) => manager.GetPageAsync(filter);
    private static async Task<ApiResult<ScopeDetailDto>> GetDetail(Guid id, ScopeManager manager, Localizer localizer) => (await manager.GetDetailAsync(id)) is { } x ? x : NotFound(localizer.Get(Localizer.ScopeNotFound));
    private static async Task<ApiResult<ScopeDetailDto>> Create(ScopeAddDto dto, ScopeManager manager, Localizer localizer) => (await manager.AddAsync(dto)) is { } x
        ? TypedResults.Created($"/api/Scopes/{x.Id}", x)
        : Problem(localizer.Get(Localizer.IAM_ApiSavedDetailsUnavailable, localizer.Get(Localizer.IAM_ApiScopeName)));
    private static async Task<ApiResult<ScopeDetailDto>> Update(Guid id, ScopeUpdateDto dto, ScopeManager manager, Localizer localizer) => (await manager.UpdateAsync(id, dto)) is { } x
        ? x
        : NotFound(localizer.Get(Localizer.IAM_ApiUpdateEntityNotFound, localizer.Get(Localizer.IAM_ApiScopeName)));
    private static async Task<ApiResult<bool>> Delete(Guid id, ScopeManager manager, Localizer localizer) => await manager.DeleteAsync(id)
        ? TypedResults.NoContent()
        : NotFound(localizer.Get(Localizer.IAM_ApiEntityAlreadyDeleted, localizer.Get(Localizer.IAM_ApiScopeName)));
}
