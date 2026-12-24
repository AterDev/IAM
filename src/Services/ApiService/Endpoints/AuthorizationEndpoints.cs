using ApiService.Models;
using IAMMod.Managers;
using IAMMod.Models.AuthorizationDtos;

namespace ApiService.Endpoints;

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
