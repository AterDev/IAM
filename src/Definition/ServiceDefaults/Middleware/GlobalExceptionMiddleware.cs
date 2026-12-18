using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Perigon.AspNetCore.Models;
using Share.Exceptions;

namespace ServiceDefaults.Middleware;

public class GlobalExceptionMiddleware(RequestDelegate next, Localizer localizer, ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (PostgresException ex) when (!context.Response.HasStarted && ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, localizer.Get(Localizer.HttpConflict));
        }
        catch (PostgresException ex) when (!context.Response.HasStarted && ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, localizer.Get(Localizer.HttpReference));
        }
        catch (BusinessException ex) when (!context.Response.HasStarted)
        {
            await WriteErrorAsync(context, ex.StatusCodes, localizer.Get(ex.LanguageKey));
        }
        catch (BadHttpRequestException ex) when (!context.Response.HasStarted && !context.RequestAborted.IsCancellationRequested)
        {
            await WriteErrorAsync(context, ex.StatusCode, GetDetail(localizer, ex.StatusCode));
        }
        catch (Exception ex) when (!context.Response.HasStarted && !context.RequestAborted.IsCancellationRequested)
        {
            logger.LogError(ex, "Unhandled request failure. Trace identifier: {TraceIdentifier}", context.TraceIdentifier);
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError, localizer.Get(Localizer.HttpFailure));
        }
    }

    public static Task WriteEmptyErrorAsync(HttpContext context)
    {
        var status = context.Response.StatusCode;
        var messages = context.RequestServices.GetRequiredService<Localizer>();
        return WriteErrorAsync(context, status, GetDetail(messages, status));
    }

    private static string GetDetail(Localizer messages, int status) => messages.Get(status switch
    {
        401 => Localizer.HttpUnauthorized,
        403 => Localizer.Forbidden,
        404 => Localizer.HttpNotFound,
        405 => Localizer.HttpMethod,
        409 => Localizer.HttpConflict,
        413 => Localizer.HttpTooLarge,
        415 => Localizer.HttpMedia,
        429 => Localizer.HttpRateLimit,
        >= 500 => Localizer.HttpFailure,
        _ => Localizer.HttpInvalidRequest
    });

    public static Task WriteErrorAsync(HttpContext context, int status, string detail)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(
            new ErrorResult(detail, context.TraceIdentifier, status: status),
            MiddlewareJsonContext.Default.ErrorResult);
    }
}
