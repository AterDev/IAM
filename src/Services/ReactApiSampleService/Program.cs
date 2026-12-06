using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Authorization;
using Perigon.AspNetCore.Constants;
using ReactApiSampleService;
using ServiceDefaults;

const string ReactSampleApiPolicy = "ReactSampleApi";

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AddMiddlewareServices();
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .GetChildren()
    .Select(section => section.Value)
    .Where(value => !string.IsNullOrWhiteSpace(value))
    .Select(value => value!)
    .ToArray();
builder.Services.Configure<CorsOptions>(options =>
{
    // ServiceDefaults' shared policy is intentionally permissive for generic samples.
    // This API replaces it with an explicit allow-list for the React application.
    options.AddPolicy(AppConst.Default, policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins);
        }

        policy.AllowAnyMethod().AllowAnyHeader();
    });
});
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(ReactSampleApiPolicy, policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(static context =>
            context.User.FindAll("scope")
                .Concat(context.User.FindAll("scp"))
                .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                .Contains("ReactSampleAPI", StringComparer.Ordinal));
    });
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, ReactApiJsonContext.Default));

var app = builder.Build();
app.UseMiddlewareServices();
app.MapDefaultEndpoints();

app.MapGet("/api/public", () => TypedResults.Ok(
        new ReactPublicMessageDto("React 示例 API 的公开端点", DateTime.UtcNow)))
    .WithName("ReactApiPublic")
    .WithTags("ReactSample");

app.MapGet("/api/protected", GetProtected)
    .RequireAuthorization(ReactSampleApiPolicy)
    .WithName("ReactApiProtected")
    .WithTags("ReactSample");

app.Run();

static Ok<ReactProtectedMessageDto> GetProtected(HttpContext context) =>
    TypedResults.Ok(new ReactProtectedMessageDto(
        "React 示例 API 的受保护端点",
        context.User.FindFirst("sub")?.Value,
        context.User.Identity?.Name ?? context.User.FindFirst("name")?.Value,
        DateTime.UtcNow));
