using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Metadata;

namespace Share.Implement;

public sealed class ApiResult<T> : IResult, IEndpointMetadataProvider
{
    private readonly IResult _result;

    private ApiResult(IResult result) => _result = result;

    public static implicit operator ApiResult<T>(T value) => new(TypedResults.Ok(value));
    public static implicit operator ApiResult<T>(Ok<T> result) => new(result);
    public static implicit operator ApiResult<T>(Created<T> result) => new(result);
    public static implicit operator ApiResult<T>(Accepted<T> result) => new(result);
    public static implicit operator ApiResult<T>(Ok result) => new(result);
    public static implicit operator ApiResult<T>(Created result) => new(result);
    public static implicit operator ApiResult<T>(Accepted result) => new(result);
    public static implicit operator ApiResult<T>(NoContent result) => new(result);
    public static implicit operator ApiResult<T>(BadRequest result) => new(result);
    public static implicit operator ApiResult<T>(NotFound result) => new(result);
    public static implicit operator ApiResult<T>(Conflict result) => new(result);
    public static implicit operator ApiResult<T>(UnauthorizedHttpResult result) => new(result);
    public static implicit operator ApiResult<T>(ForbidHttpResult result) => new(result);
    public static implicit operator ApiResult<T>(ProblemHttpResult result) => new(result);

    public Task ExecuteAsync(HttpContext httpContext) => _result.ExecuteAsync(httpContext);

    static void IEndpointMetadataProvider.PopulateMetadata(MethodInfo method, EndpointBuilder builder)
    {
        builder.Metadata.Add(new ProducesResponseTypeMetadata(StatusCodes.Status200OK, typeof(T), ["application/json"]));
    }
}
