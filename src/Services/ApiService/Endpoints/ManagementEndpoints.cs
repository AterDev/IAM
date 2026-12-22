using ApiService.Models;
using IAMMod.Managers;
using IAMMod.Models.AuditLogDtos;
using IAMMod.Models.AuthorizationDtos;
using IAMMod.Models.LoginSessionDtos;
using IAMMod.Models.OrganizationDtos;
using IAMMod.Models.PermissionDtos;
using IAMMod.Models.ResourceDtos;
using IAMMod.Models.RoleDtos;
using IAMMod.Models.ScopeDtos;
using IAMMod.Models.UserDtos;
using Microsoft.AspNetCore.Mvc;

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

public sealed class AuthorizationEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = MapGroup(endpoints, "/api/Authorization", "Authorization").RequireAuthorization();
        group.MapGet("", GetAll).WithName("Authorization_GetUserAuthorizations");
        group.MapDelete("/{id:guid}", Revoke).WithName("Authorization_RevokeAuthorization");
        group.MapDelete("/client/{clientId:guid}", RevokeClient).WithName("Authorization_RevokeClientAuthorizations");
    }

    private static async Task<ApiResult<List<UserAuthorizationDto>>> GetAll(HttpContext context, ConsentManager manager)
    {
        var userId = UserId(context);
        if (string.IsNullOrWhiteSpace(userId)) return TypedResults.Unauthorized();
        var authorizations = await manager.GetUserConsentsAsync(userId);
        return authorizations.Select(a => new UserAuthorizationDto
        {
            Id = a.Id,
            ClientId = a.Client?.ClientId ?? string.Empty,
            ClientName = a.Client?.DisplayName ?? a.Client?.ClientId ?? "Unknown",
            Scopes = a.Scopes ?? string.Empty,
            Type = a.Type ?? string.Empty,
            Status = a.Status ?? string.Empty,
            CreationDate = a.CreationDate,
            ExpirationDate = a.ExpirationDate,
        }).ToList();
    }

    private static async Task<ApiResult<ApiMessageDto>> Revoke(Guid id, HttpContext context, ConsentManager manager, Localizer localizer)
    {
        if (id == Guid.Empty) return BadRequest(localizer.Get(Localizer.IAM_ApiInvalidAuthorizationId));
        var userId = UserId(context);
        if (string.IsNullOrWhiteSpace(userId)) return TypedResults.Unauthorized();
        return await manager.RevokeAuthorizationAsync(userId, id)
            ? new ApiMessageDto(Localizer.Message(Localizer.ApiAuthorizationRevoked))
            : NotFound(localizer.Get(Localizer.IAM_ApiAuthorizationNotFoundOrRevoked));
    }

    private static async Task<ApiResult<ApiMessageDto>> RevokeClient(Guid clientId, HttpContext context, ConsentManager manager, Localizer localizer)
    {
        if (clientId == Guid.Empty) return BadRequest(localizer.Get(Localizer.IAM_ApiInvalidClientId));
        var userId = UserId(context);
        if (string.IsNullOrWhiteSpace(userId)) return TypedResults.Unauthorized();
        return await manager.RevokeConsentAsync(userId, clientId)
            ? new ApiMessageDto(Localizer.Message(Localizer.ApiClientGrantsRevoked))
            : NotFound(localizer.Get(Localizer.IAM_ApiNoClientAuthorizations));
    }

    private static string? UserId(HttpContext context) => context.User.FindFirst("sub")?.Value
        ?? context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
}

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
