using ApiService.Models;
using IAMMod.Managers;
using IAMMod.Models.AccountDtos;
using IAMMod.Models.UserDtos;
using Microsoft.AspNetCore.Http.HttpResults;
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
