using IAMMod.Models.SiteDtos;
using IAMMod.Services;

namespace ApiService.Endpoints;

public sealed class SiteEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        MapGroup(endpoints, "/api/Site", "Site")
            .MapGet("/configuration", GetConfiguration)
            .WithName("Site_GetConfiguration").AllowAnonymous();
    }

    public static SiteConfigurationDto GetConfiguration(HttpContext context, [FromServices] ActiveDirectoryOptions options)
    {
        context.Response.Headers.CacheControl = "no-store";
        return new(options.Available);
    }
}
