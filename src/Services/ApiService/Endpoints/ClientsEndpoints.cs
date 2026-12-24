using IAMMod.Managers;
using IAMMod.Models.AuthorizationDtos;
using IAMMod.Models.ClientDtos;
using IAMMod.Models.PermissionDtos;

namespace ApiService.Endpoints;

public sealed class ClientsEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = MapGroup(endpoints, "/api/Clients", "Clients", WebConst.AdminUser);
        group.MapPost("/filter", GetPage).WithName("Clients_GetClients");
        group.MapGet("/{id:guid}", GetDetail).WithName("Clients_GetDetail");
        group.MapPost("", Create).WithName("Clients_CreateClient").Produces<string>().Produces(StatusCodes.Status204NoContent).RequireAuthorization(WebConst.AdminUser);
        group.MapPost("/register", Register).WithName("Clients_RegisterClient").RequireAuthorization();
        group.MapGet("/my-clients", GetMine).WithName("Clients_GetMyClients").RequireAuthorization();
        group.MapGet("/pending-registrations", GetPending).WithName("Clients_GetPendingRegistrations").RequireAuthorization(WebConst.AdminUser);
        group.MapPost("/{id:guid}/approve", Approve).WithName("Clients_ApproveClient").RequireAuthorization(WebConst.AdminUser);
        group.MapPut("/{id:guid}", Update).WithName("Clients_UpdateClient").RequireAuthorization(WebConst.AdminUser);
        group.MapDelete("/{id:guid}", Delete).WithName("Clients_DeleteClient").RequireAuthorization(WebConst.AdminUser);
        group.MapPost("/{id:guid}/secret:rotate", Rotate).WithName("Clients_RotateSecret").RequireAuthorization();
        group.MapGet("/{id:guid}/secrets", GetSecrets).WithName("Clients_GetSecrets").RequireAuthorization();
        group.MapPost("/{id:guid}/scopes", AssignScopes).WithName("Clients_AssignScopes").RequireAuthorization(WebConst.AdminUser);
        group.MapGet("/{id:guid}/authorizations", GetAuthorizations).WithName("Clients_GetAuthorizations").RequireAuthorization();
        group.MapPost("/{id:guid}/permissions", AssignPermissions).WithName("Clients_AssignPermissions").RequireAuthorization(WebConst.AdminUser);
        group.MapGet("/{id:guid}/permissions", GetPermissions).WithName("Clients_GetPermissions").RequireAuthorization(WebConst.AdminUser);
        group.MapPost("/{id:guid}/permission-tree", GetPermissionTree).WithName("Clients_GetPermissionTree").RequireAuthorization(WebConst.AdminUser);
        group.MapPost("/{id:guid}/menu-permissions:sync", SyncMenuPermissions).WithName("Clients_SyncMenuPermissions").RequireAuthorization(WebConst.AdminUser);
    }
    private static Task<PageList<ClientItemDto>> GetPage(ClientFilterDto filter, ClientManager manager) => manager.GetPageAsync(filter);
    private static async Task<ApiResult<ClientDetailDto>> GetDetail(Guid id, ClientManager manager, Localizer localizer) => (await manager.GetDetailAsync(id)) is { } x ? x : NotFound(localizer.Get(Localizer.IAM_ClientNotFound));
    private static async Task<IResult> Create(ClientAddDto dto, ClientManager manager)
    {
        var secret = await manager.AddAsync(dto);
        return secret is null ? TypedResults.NoContent() : TypedResults.Ok(secret);
    }
    private static async Task<ApiResult<ClientRegistrationResultDto>> Register(ClientRegistrationRequestDto dto, ClientManager manager) => await manager.RegisterAsync(dto);
    private static Task<List<ClientDetailDto>> GetMine(ClientManager manager) => manager.GetMyClientsAsync();
    private static Task<List<ClientDetailDto>> GetPending(ClientManager manager) => manager.GetPendingRegistrationsAsync();
    private static async Task<ApiResult<ClientRegistrationResultDto>> Approve(Guid id, ClientApprovalDto? dto, ClientManager manager) => await manager.ApproveAsync(id, dto?.SecretExpirationDays ?? 180);
    private static async Task<ApiResult<ClientDetailDto>> Update(Guid id, ClientUpdateDto dto, ClientManager manager, Localizer localizer) => (await manager.UpdateAsync(id, dto)) is { } x
        ? x
        : NotFound(localizer.Get(Localizer.IAM_ApiUpdateEntityNotFound, localizer.Get(Localizer.IAM_ApiClientName)));
    private static async Task<ApiResult<bool>> Delete(Guid id, ClientManager manager, Localizer localizer) => await manager.DeleteAsync(id)
        ? TypedResults.NoContent()
        : NotFound(localizer.Get(Localizer.IAM_ApiEntityAlreadyDeleted, localizer.Get(Localizer.IAM_ApiClientName)));
    private static async Task<ApiResult<ClientSecretDto>> Rotate(Guid id, ClientManager manager, Localizer localizer) => (await manager.RotateSecretAsync(id)) is { } x
        ? new ClientSecretDto { Secret = x }
        : Problem(localizer.Get(Localizer.IAM_ApiClientSecretUnavailable));
    private static Task<List<ClientSecretHistoryDto>> GetSecrets(Guid id, ClientManager manager) => manager.GetSecretsAsync(id);
    private static async Task<ApiResult<bool>> AssignScopes(Guid id, ClientScopeAssignDto dto, ClientManager manager, Localizer localizer) => await manager.AssignScopesAsync(id, dto.ScopeIds)
        ? TypedResults.NoContent()
        : BadRequest(localizer.Get(Localizer.IAM_ApiClientScopesNotChanged));
    private static Task<List<AuthorizationItemDto>> GetAuthorizations(Guid id, ClientManager manager) => manager.GetAuthorizationsAsync(id);
    private static async Task<ApiResult<bool>> AssignPermissions(Guid id, List<string> codes, PermissionManager manager, Localizer localizer) => await manager.AssignClientPermissionsAsync(id, codes)
        ? TypedResults.NoContent()
        : BadRequest(localizer.Get(Localizer.IAM_ApiClientPermissionsNotChanged));
    private static Task<List<string>> GetPermissions(Guid id, PermissionManager manager) => manager.GetClientPermissionCodesAsync(id);
    private static Task<List<PermissionTreeNodeDto>> GetPermissionTree(Guid id, PermissionFilterDto filter, PermissionManager manager) => manager.GetClientPermissionTreeAsync(id, filter);
    private static async Task<ApiResult<bool>> SyncMenuPermissions(Guid id, ClientPermissionSyncDto dto, PermissionManager manager, HttpContext context, Localizer localizer) => await manager.SyncClientMenuPermissionsAsync(id, dto, context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString())
        ? TypedResults.NoContent()
        : BadRequest(localizer.Get(Localizer.IAM_ApiClientMenuPermissionsNotSynced));
}
