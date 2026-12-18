using IAMMod.Models.AuthorizationPolicyDtos;
using IAMMod.Services;

namespace ApiService.Endpoints;

public sealed class AuthorizationPoliciesEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = MapGroup(endpoints, "/api/AuthorizationPolicies", "AuthorizationPolicies", WebConst.AdminUser);
        group.MapGet("/defaults", GetDefaults).WithName("AuthorizationPolicies_GetDefaults");
        group.MapPut("/defaults", UpdateDefaults).WithName("AuthorizationPolicies_UpdateDefaults");
        group.MapGet("/{clientId:guid}", GetPolicy).WithName("AuthorizationPolicies_GetPolicy");
        group.MapPut("/{clientId:guid}", UpdatePolicy).WithName("AuthorizationPolicies_UpdatePolicy");
    }

    public static async Task<ApiResult<AuthorizationPolicyItemDto>> GetDefaults(AuthorizationPolicyService policies)
        => (await policies.ReadAsync(null))!;

    public static async Task<ApiResult<AuthorizationPolicyItemDto>> GetPolicy(Guid clientId, AuthorizationPolicyService policies)
    {
        var result = await policies.ReadAsync(clientId);
        return result is null ? NotFound(Localizer.Message(Localizer.ClientNotFound)) : result;
    }

    public static Task<ApiResult<AuthorizationPolicyItemDto>> UpdateDefaults(AuthorizationPolicyUpdateDto data, AuthorizationPolicyService policies)
        => SaveAsync(null, data, policies);

    public static Task<ApiResult<AuthorizationPolicyItemDto>> UpdatePolicy(Guid clientId, AuthorizationPolicyUpdateDto data, AuthorizationPolicyService policies)
        => SaveAsync(clientId, data, policies);

    private static async Task<ApiResult<AuthorizationPolicyItemDto>> SaveAsync(
        Guid? clientId, AuthorizationPolicyUpdateDto data, AuthorizationPolicyService policies)
    {
        if (!AuthorizationPolicyService.IsValid(data, !clientId.HasValue))
        {
            return BadRequest(Localizer.Message(Localizer.PolicyInvalidSettings));
        }
        var result = await policies.SaveAsync(clientId, data);
        return result is null ? NotFound(Localizer.Message(Localizer.PolicyTargetMissing)) : result;
    }
}
