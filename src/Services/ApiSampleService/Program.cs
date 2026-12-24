using System.Security.Claims;
using ApiSampleService;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;
var issuer = configuration["Authentication:Issuer"]?.TrimEnd('/')
    ?? throw new InvalidOperationException("Authentication:Issuer is required.");
var audience = configuration["Authentication:Audience"] ?? "sample_api";
var allowedOrigin = configuration["Cors:Origin"];

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (Uri.TryCreate(allowedOrigin, UriKind.Absolute, out var origin)
            && origin.Scheme == Uri.UriSchemeHttps)
        {
            policy.WithOrigins(origin.AbsoluteUri.TrimEnd('/'));
        }
        policy.AllowAnyHeader().AllowAnyMethod();
    });
});

builder.Services.AddHttpClient("iam-session", client =>
{
    client.BaseAddress = new Uri(issuer + "/");
    client.Timeout = TimeSpan.FromSeconds(5);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = issuer;
        options.RequireHttpsMetadata = true;
        // JWT signature validation alone cannot detect an IAM session that has ended.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                // Machine tokens have no user login session.
                if (context.Principal?.HasClaim("gty", "client_credentials") == true) return;
                var http = context.HttpContext;
                using var client = http.RequestServices.GetRequiredService<IHttpClientFactory>().CreateClient("iam-session");
                using var request = new HttpRequestMessage(HttpMethod.Get, "connect/session-status");
                request.Headers.Authorization = System.Net.Http.Headers.AuthenticationHeaderValue.Parse(
                    http.Request.Headers.Authorization.ToString());
                try
                {
                    using var response = await client.SendAsync(request, http.RequestAborted);
                    if (response.StatusCode != System.Net.HttpStatusCode.OK)
                        context.Fail("IAM session is not active.");
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                {
                    context.Fail("IAM session could not be verified.");
                }
            }
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            NameClaimType = "name",
            ClockSkew = TimeSpan.FromMinutes(1),
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SampleApi", policy =>
        policy.RequireAssertion(context =>
            context.User.FindAll("scope")
                .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                .Contains(audience, StringComparer.Ordinal)));
});
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, SampleJsonContext.Default));

var app = builder.Build();
app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/public", () => TypedResults.Ok(
    new SampleMessageDto("这是一个公开端点，无需认证", DateTime.UtcNow)));
app.MapGet("/api/protected", (HttpContext context) => TypedResults.Ok(
    new ProtectedMessageDto("这是一个受保护端点，需要有效的 JWT 令牌",
        context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
        context.User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray(),
        DateTime.UtcNow)))
    .RequireAuthorization("SampleApi");
WeatherForecastEndpoints.MapEndpoints(app);

app.Run();
