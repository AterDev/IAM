using IAMMod.Managers;
using IAMMod.Models.AuditLogDtos;

namespace ApiService.Endpoints;

public sealed class AuditTrailEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = MapGroup(endpoints, "/api/AuditTrail", "AuditTrail", WebConst.AdminUser);
        group.MapPost("/filter", GetPage).WithName("AuditTrail_GetAuditLogs");
        group.MapGet("/{id:guid}", GetDetail).WithName("AuditTrail_GetDetail");
    }

    private static Task<PageList<AuditLogItemDto>> GetPage(AuditLogFilterDto filter, AuditLogManager manager) => manager.GetPageAsync(filter);

    private static async Task<ApiResult<AuditLogDetailDto>> GetDetail(Guid id, AuditLogManager manager, Localizer localizer)
    {
        var result = await manager.GetDetailAsync(id);
        return result is null ? NotFound(localizer.Get(Localizer.IAM_ApiAuditLogNotFound)) : result;
    }
}
