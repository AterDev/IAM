using IAMMod.Managers;
using IAMMod.Models.OAuthDtos;
using Microsoft.AspNetCore.Cors;

namespace ApiService.Endpoints;

public sealed class DiscoveryEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/.well-known")
            .WithTags("Discovery")
            .RequireCors(AppConst.Default)
            .AllowAnonymous();
        group.MapGet("/openid-configuration", GetConfiguration).WithName("Discovery_GetConfiguration");
        group.MapGet("/jwks", GetJwks).WithName("Discovery_GetJwks");
    }

    private static async Task<IResult> GetConfiguration(
        DiscoveryManager discoveryManager,
        IConfiguration configuration,
        ILogger<DiscoveryEndpoints> logger)
    {
        try
        {
            var issuer = configuration["Authentication:Issuer"] ?? throw new InvalidOperationException("Issuer is not configured.");
            return TypedResults.Ok(await discoveryManager.GetConfigurationAsync(issuer));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to generate OIDC configuration");
            return Problem(Localizer.Message(Localizer.IAM_DiscoveryConfigurationUnavailable), statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    private static async Task<IResult> GetJwks(
        SigningKeyManager signingKeyManager,
        DiscoveryManager discoveryManager,
        ILogger<DiscoveryEndpoints> logger)
    {
        try
        {
            var validKeys = await signingKeyManager.GetValidPublicKeysAsync();
            return TypedResults.Ok(await discoveryManager.GetJwksAsync(validKeys));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to generate JWKS");
            return Problem(Localizer.Message(Localizer.IAM_DiscoverySigningKeysUnavailable), statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
