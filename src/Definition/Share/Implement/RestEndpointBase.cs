using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Share.Implement;

/// <summary>Common helpers for statically registered Minimal API endpoint groups.</summary>
public abstract class RestEndpointBase
{
    protected static RouteGroupBuilder MapGroup(
        IEndpointRouteBuilder endpoints,
        string pattern,
        string tag,
        string? authorizationPolicy = null)
    {
        var group = endpoints.MapGroup(pattern).WithTags(tag);
        return string.IsNullOrWhiteSpace(authorizationPolicy)
            ? group
            : group.RequireAuthorization(authorizationPolicy);
    }

    protected static ProblemHttpResult BadRequest(string? detail = null) =>
        Problem(detail, StatusCodes.Status400BadRequest);

    protected static ProblemHttpResult Conflict(string? detail = null) =>
        Problem(detail, StatusCodes.Status409Conflict);

    protected static ProblemHttpResult NotFound(string? detail = null) =>
        Problem(detail, StatusCodes.Status404NotFound);

    protected static ProblemHttpResult Forbid(string? detail = null) =>
        Problem(detail, StatusCodes.Status403Forbidden);

    protected static ProblemHttpResult Problem(string? detail = null, int statusCode = StatusCodes.Status500InternalServerError) =>
        TypedResults.Problem(detail: detail, statusCode: statusCode, title: Localizer.Message(statusCode switch
        {
            401 => Localizer.TitleUnauthorized,
            403 => Localizer.TitleForbidden,
            404 => Localizer.TitleNotFound,
            409 => Localizer.TitleConflict,
            >= 500 => Localizer.TitleServerFailure,
            _ => Localizer.TitleInvalidRequest
        }));
}
