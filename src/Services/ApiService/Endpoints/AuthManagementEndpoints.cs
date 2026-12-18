using ApiService.Models;
using Perigon.PostgreSQL;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EntityFramework.AppDbContext;
using IAMMod.Managers;
using IAMMod.Services;
using IAMMod.Models.AccountDtos;
using IAMMod.Models.AdminAuthDtos;
using IAMMod.Models.AuthorizationDtos;
using IAMMod.Models.ClientDtos;
using IAMMod.Models.LoginSessionDtos;
using IAMMod.Models.PermissionDtos;
using IAMMod.Models.UserDtos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.IdentityModel.Tokens;
using Perigon.AspNetCore.Services;
using Share.Exceptions;

namespace ApiService.Endpoints;

public sealed class AccountEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/Account").WithTags("Account");
        group.MapPost("/register", Register).WithName("Account_Register").AllowAnonymous();
        group.MapPost("/forgot-password", ForgotPassword).WithName("Account_ForgotPassword").AllowAnonymous();
        group.MapPost("/reset-password", ResetPassword).WithName("Account_ResetPassword").AllowAnonymous();
        var authenticated = group.MapGroup("").RequireAuthorization();
        authenticated.MapPost("/change-password", ChangePassword).WithName("Account_ChangePassword");
        authenticated.MapGet("/mfa", GetMfaStatus).WithName("Account_GetMfaStatus");
        authenticated.MapPost("/mfa/setup", BeginMfaSetup).WithName("Account_BeginMfaSetup");
        authenticated.MapPost("/mfa/enable", EnableMfa).WithName("Account_EnableMfa");
        authenticated.MapPost("/mfa/disable", DisableMfa).WithName("Account_DisableMfa");
        authenticated.MapPost("/mfa/recovery-codes/regenerate", RegenerateRecoveryCodes).WithName("Account_RegenerateRecoveryCodes");
    }

    private static async Task<ApiResult<UserDetailDto>> Register(RegisterRequestDto dto, UserManager manager, HttpContext context, ILogger<AccountEndpoints> logger, Localizer localizer)
    {
        try
        {
            var result = await manager.RegisterSelfServiceAsync(new UserAddDto
            {
                UserName = dto.UserName,
                Email = dto.Email,
                PhoneNumber = dto.PhoneNumber,
                Password = dto.Password,
                EmailConfirmed = false,
                PhoneNumberConfirmed = false,
                LockoutEnabled = true,
            }, context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString());
            return result is null
                ? Problem(localizer.Get(Localizer.IAM_ApiRegistrationDetailsUnavailable))
                : TypedResults.Created($"/api/Account/register/{result.Id}", result);
        }
        catch (BusinessException ex) { return BusinessError(ex, localizer); }
        catch (Exception ex) { logger.LogError(ex, "Error handling self-service registration"); return Problem(localizer.Get(Localizer.IAM_ApiRegistrationServerFailure)); }
    }

    private static async Task<ApiResult<ApiMessageDto>> ForgotPassword(ForgotPasswordRequestDto dto, UserManager manager, HttpContext context, ILogger<AccountEndpoints> logger, Localizer localizer)
    {
        try { await manager.RequestPasswordResetAsync(dto.Email, context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString()); return new ApiMessageDto(Localizer.Message(Localizer.ApiResetAccepted)); }
        catch (BusinessException ex) { return BusinessError(ex, localizer); }
        catch (Exception ex) { logger.LogError(ex, "Error handling forgot password request"); return Problem(localizer.Get(Localizer.IAM_ApiPasswordResetRequestFailure)); }
    }

    private static async Task<ApiResult<ApiMessageDto>> ResetPassword(ResetPasswordRequestDto dto, UserManager manager, HttpContext context, ILogger<AccountEndpoints> logger, Localizer localizer)
    {
        try { await manager.ResetPasswordAsync(dto.Email, dto.Code, dto.NewPassword, context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString()); return new ApiMessageDto(Localizer.Message(Localizer.ApiResetCompleted)); }
        catch (BusinessException ex) { return BusinessError(ex, localizer); }
        catch (Exception ex) { logger.LogError(ex, "Error resetting password"); return Problem(localizer.Get(Localizer.IAM_ApiPasswordResetServerFailure)); }
    }

    private static async Task<ApiResult<ApiMessageDto>> ChangePassword(ChangePasswordRequestDto dto, UserManager manager, HttpContext context, ILogger<AccountEndpoints> logger, IUserContext user, Localizer localizer)
    {
        if (user.UserId == Guid.Empty)
        {
            return TypedResults.Unauthorized();
        }

        try { await manager.ChangeOwnPasswordAsync(user.UserId, dto.CurrentPassword, dto.NewPassword, context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString()); return new ApiMessageDto(Localizer.Message(Localizer.ApiPasswordChanged)); }
        catch (BusinessException ex) { logger.LogWarning(ex, "Password change rejected"); return BusinessError(ex, localizer); }
    }

    private static async Task<ApiResult<MfaStatusDto>> GetMfaStatus(MfaManager manager, IUserContext user) => user.UserId == Guid.Empty ? TypedResults.Unauthorized() : await manager.GetStatusAsync(user.UserId);
    private static async Task<ApiResult<MfaSetupResponseDto>> BeginMfaSetup(MfaManager manager, IUserContext user, IConfiguration configuration, HttpContext context) => user.UserId == Guid.Empty ? TypedResults.Unauthorized() : await manager.BeginSetupAsync(user.UserId, ResolveIssuer(configuration, context));
    private static async Task<ApiResult<MfaRecoveryCodesResponseDto>> EnableMfa(EnableMfaRequestDto dto, MfaManager manager, IUserContext user, ILogger<AccountEndpoints> logger, Localizer localizer)
    { if (user.UserId == Guid.Empty) { return TypedResults.Unauthorized(); } try { return await manager.EnableAsync(user.UserId, dto.Code); } catch (BusinessException ex) { logger.LogWarning(ex, "MFA enable rejected"); return BusinessError(ex, localizer); } }
    private static async Task<ApiResult<ApiMessageDto>> DisableMfa(DisableMfaRequestDto dto, MfaManager manager, IUserContext user, ILogger<AccountEndpoints> logger, Localizer localizer)
    { if (user.UserId == Guid.Empty) { return TypedResults.Unauthorized(); } try { await manager.DisableAsync(user.UserId, dto.Code); return new ApiMessageDto(Localizer.Message(Localizer.ApiMfaDisabled)); } catch (BusinessException ex) { logger.LogWarning(ex, "MFA disable rejected"); return BusinessError(ex, localizer); } }
    private static async Task<ApiResult<MfaRecoveryCodesResponseDto>> RegenerateRecoveryCodes(RegenerateRecoveryCodesRequestDto dto, MfaManager manager, IUserContext user, ILogger<AccountEndpoints> logger, Localizer localizer)
    { if (user.UserId == Guid.Empty) { return TypedResults.Unauthorized(); } try { return await manager.RegenerateRecoveryCodesAsync(user.UserId, dto.Code); } catch (BusinessException ex) { logger.LogWarning(ex, "MFA recovery code regeneration rejected"); return BusinessError(ex, localizer); } }
    private static ProblemHttpResult BusinessError(BusinessException exception, Localizer localizer) =>
        Problem(detail: localizer.Get(exception.LanguageKey), statusCode: exception.StatusCodes);
    private static string ResolveIssuer(IConfiguration configuration, HttpContext context) => configuration["Authentication:DisplayName"]?.Trim() ?? configuration["Otel:Service:Name"]?.Trim() ?? (Uri.TryCreate(configuration["Authentication:Issuer"] ?? configuration["Authentication:Jwt:ValidIssuer"], UriKind.Absolute, out var uri) ? uri.Host : context.Request.Host.Host);
}

public sealed class AdminAuthEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = MapGroup(endpoints, "/api/admin", "AdminAuth");
        group.MapPost("/login", Login).WithName("AdminAuth_Login").AllowAnonymous();
        var auth = group.MapGroup("").RequireAuthorization();
        auth.MapGet("/me", GetCurrentUser).WithName("AdminAuth_GetCurrentUser");
        auth.MapPost("/logout", Logout).WithName("AdminAuth_Logout");
    }

    private static async Task<ApiResult<AdminLoginResponseDto>> Login(AdminLoginDto dto, UserManager users, RoleManager roles, DefaultDbContext db, SigningKeyManager keys, JwtService jwt, SessionManager sessions, HttpContext context, ILogger<AdminAuthEndpoints> logger, Localizer localizer)
    {
        var ip = context.Connection.RemoteIpAddress?.ToString(); var agent = context.Request.Headers.UserAgent.ToString();
        var detail = await users.ValidateCredentialsAsync(dto.Email, dto.Password, ip, agent);
        if (detail is null)
        {
            return Problem(localizer.Get(Localizer.IAM_InvalidUserOrPassword));
        }

        var user = await users.FindAsync(detail.Id); if (user is null)
        {
            return Problem(localizer.Get(Localizer.IAM_NotFoundUser));
        }

        var roleNames = await roles.GetRoleNamesByIdsAsync(await db.UserRoles.Where(x => x.UserId == user.Id).Select(x => x.RoleId).ToScalarListAsync());
        var expires = jwt.ExpiredSecond; var sid = Guid.CreateVersion7().ToString(); var expiry = DateTimeOffset.UtcNow.AddSeconds(expires);
        await sessions.AddAsync(new LoginSessionAddDto { UserId = user.Id, SessionId = sid, IpAddress = ip, UserAgent = agent, DeviceInfo = agent, ExpirationTime = expiry }, ip, agent);
        jwt.Claims = [new Claim(ClaimTypes.Name, user.UserName), new Claim(ClaimTypes.Email, user.Email ?? string.Empty), new Claim(JwtRegisteredClaimNames.Sid, sid)];
        var signingKey = await keys.GetActiveSigningKeyAsync(); if (signingKey is null) { logger.LogError("No active signing key found for JWT generation."); return Problem(localizer.Get(Localizer.IAM_ApiNoActiveSigningKey)); }
        using var rsa = RSAHelper.ImportPrivateKey(signingKey.PrivateKey); var credentials = new SigningCredentials(new RsaSecurityKey(rsa) { KeyId = signingKey.KeyId }, SecurityAlgorithms.RsaSha256) { CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false } };
        return new AdminLoginResponseDto { AccessToken = jwt.GetToken(credentials, user.Id.ToString(), [.. roleNames]), TokenType = "Bearer", ExpiresIn = expires, SessionId = sid, User = new AdminUserInfo { Id = user.Id, UserName = user.UserName, Email = user.Email, Roles = roleNames } };
    }

    private static async Task<ApiResult<AdminUserInfo>> GetCurrentUser(UserManager users, RoleManager roles, DefaultDbContext db, IUserContext current, Localizer localizer)
    {
        if (current.UserId == Guid.Empty)
        {
            return TypedResults.Unauthorized();
        }

        var user = await users.FindAsync(current.UserId); if (user is null)
        {
            return NotFound(localizer.Get(Localizer.IAM_UserNotFound));
        }

        var names = await roles.GetRoleNamesByIdsAsync(await db.UserRoles.Where(x => x.UserId == user.Id).Select(x => x.RoleId).ToScalarListAsync());
        return new AdminUserInfo { Id = user.Id, UserName = user.UserName, Email = user.Email, Roles = names };
    }

    private static async Task<ApiResult<ApiMessageDto>> Logout(SessionManager sessions, TokenManager tokens, BackChannelLogoutService backChannel, IUserContext user, HttpContext context, ILogger<AdminAuthEndpoints> logger)
    {
        if (user.UserId == Guid.Empty)
        {
            return TypedResults.Unauthorized();
        }

        var sid = context.User.FindFirst(JwtRegisteredClaimNames.Sid)?.Value;
        var ip = context.Connection.RemoteIpAddress?.ToString();
        var agent = context.Request.Headers.UserAgent.ToString();
        if (string.IsNullOrWhiteSpace(sid))
        {
            return TypedResults.Unauthorized();
        }
        var session = await sessions.GetBySessionIdAsync(sid);
        if (session is not null && session.UserId == user.UserId)
        {
            await sessions.RevokeSessionAsync(session.Id, user.UserId.ToString(), ip, agent);
        }
        await tokens.RevokeAuthorizationChainAsync(user.UserId, sid, ip, agent);
        await backChannel.NotifyAsync(user.UserId, sid);

        await context.SignOutAsync(); return new ApiMessageDto(Localizer.Message(Localizer.ApiLogoutSuccess));
    }
}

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
