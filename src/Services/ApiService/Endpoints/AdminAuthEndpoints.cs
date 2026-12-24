using ApiService.Models;
using Perigon.PostgreSQL;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EntityFramework.AppDbContext;
using IAMMod.Managers;
using IAMMod.Services;
using IAMMod.Models.AdminAuthDtos;
using IAMMod.Models.LoginSessionDtos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Perigon.AspNetCore.Options;

namespace ApiService.Endpoints;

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

    private static async Task<ApiResult<AdminLoginResponseDto>> Login(AdminLoginDto dto, UserManager users, RoleManager roles, DefaultDbContext db, SigningKeyManager keys, OAuthService oauth, IOptions<JwtOption> jwt, SessionManager sessions, HttpContext context, ILogger<AdminAuthEndpoints> logger, Localizer localizer)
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
        var signingKey = await keys.GetActiveSigningKeyAsync();
        if (signingKey is null)
        {
            logger.LogError("No active signing key found for JWT generation.");
            return Problem(localizer.Get(Localizer.IAM_ApiNoActiveSigningKey));
        }

        var expires = jwt.Value.ExpiredSecond;
        var sid = Guid.CreateVersion7().ToString();
        await sessions.AddAsync(new LoginSessionAddDto
        {
            UserId = user.Id,
            SessionId = sid,
            IpAddress = ip,
            UserAgent = agent,
            DeviceInfo = agent,
            ExpirationTime = DateTimeOffset.UtcNow.AddSeconds(expires),
        }, ip, agent);

        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Sid, sid),
        ];
        return new AdminLoginResponseDto
        {
            AccessToken = oauth.GenerateToken(claims, signingKey, expires, roles: [.. roleNames]),
            TokenType = "Bearer",
            ExpiresIn = expires,
            SessionId = sid,
            User = new AdminUserInfo { Id = user.Id, UserName = user.UserName, Email = user.Email, Roles = roleNames },
        };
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
