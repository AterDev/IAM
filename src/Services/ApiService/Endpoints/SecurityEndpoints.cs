using ApiService.Models;
using IAMMod.Managers;
using IAMMod.Models.AuditLogDtos;
using IAMMod.Models.LoginSessionDtos;

namespace ApiService.Endpoints;

public sealed class SecurityEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = MapGroup(endpoints, "/api/Security", "Security", WebConst.AdminUser);
        group.MapPost("/sessions/filter", GetSessions).WithName("Security_GetSessions");
        group.MapGet("/sessions/{id:guid}", GetSession).WithName("Security_GetSessionDetail");
        group.MapPost("/sessions/{id:guid}/revoke", Revoke).WithName("Security_RevokeSession");
        group.MapPost("/sessions/revoke-all", RevokeAll).WithName("Security_RevokeAllSessions");
        group.MapPost("/logs", GetLogs).WithName("Security_GetAuditLogs");
        group.MapGet("/logs/{id:guid}", GetLog).WithName("Security_GetAuditLogDetail");
    }
    private static Task<PageList<LoginSessionItemDto>> GetSessions(LoginSessionFilterDto filter, SessionManager manager) => manager.GetPageAsync(filter);
    private static async Task<ApiResult<LoginSessionDetailDto>> GetSession(Guid id, SessionManager manager, Localizer localizer) => (await manager.GetDetailAsync(id)) is { } x ? x : NotFound(localizer.Get(Localizer.SessionNotFound));
    private static async Task<ApiResult<ApiMessageDto>> Revoke(Guid id, SessionManager manager, IUserContext user, HttpContext context, Localizer localizer) => await manager.RevokeSessionAsync(id, user.UserId.ToString(), context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString()) ? new ApiMessageDto(Localizer.Message(Localizer.ApiSessionRevoked)) : NotFound(localizer.Get(Localizer.IAM_ApiEntityAlreadyDeleted, localizer.Get(Localizer.IAM_ApiSessionName)));
    private static async Task<ApiResult<ApiMessageDto>> RevokeAll(bool exceptCurrent, SessionManager manager, IUserContext user, HttpContext context)
    {
        if (user.UserId == Guid.Empty) return TypedResults.Unauthorized();
        var currentSessionId = exceptCurrent ? context.User.FindFirst("sid")?.Value : null;
        var count = await manager.RevokeAllUserSessionsAsync(user.UserId, currentSessionId, user.UserId.ToString(), context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString());
        return new ApiMessageDto(Localizer.Message(Localizer.ApiSessionsRevoked, count)) { Count = count };
    }
    private static Task<PageList<AuditLogItemDto>> GetLogs([FromBody] AuditLogFilterDto filter, AuditLogManager manager) => manager.GetPageAsync(filter);
    private static async Task<ApiResult<AuditLogDetailDto>> GetLog(Guid id, AuditLogManager manager, Localizer localizer) => (await manager.GetDetailAsync(id)) is { } x ? x : NotFound(localizer.Get(Localizer.IAM_ApiAuditLogNotFound));
}
