using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;
var issuer = configuration["Authentication:Issuer"]?.TrimEnd('/')
    ?? throw new InvalidOperationException("Authentication:Issuer is required.");
var clientId = configuration["Authentication:ClientId"]
    ?? throw new InvalidOperationException("Authentication:ClientId is required.");
var clientSecret = configuration["Authentication:ClientSecret"]
    ?? throw new InvalidOperationException("Authentication:ClientSecret is required.");
if (string.IsNullOrWhiteSpace(clientSecret) || clientSecret is "replace-with-secret" or "<secret>")
{
    throw new InvalidOperationException("Authentication:ClientSecret must be supplied by user-secrets, an environment variable, or a secret store.");
}
var publicOriginValue = configuration["Bff:PublicOrigin"]?.TrimEnd('/');
if (!Uri.TryCreate(publicOriginValue, UriKind.Absolute, out var publicOrigin)
    || publicOrigin.Scheme != Uri.UriSchemeHttps)
{
    throw new InvalidOperationException("Bff:PublicOrigin must be an absolute HTTPS URL and must be explicitly configured.");
}
var scopes = (configuration["Authentication:Scope"] ?? "openid profile email ReactSampleAPI")
    .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
var downstreamApiValue = configuration["Bff:DownstreamApi"]?.TrimEnd('/');
Uri? downstreamApi = null;
if (!string.IsNullOrWhiteSpace(downstreamApiValue))
{
    if (!Uri.TryCreate(downstreamApiValue, UriKind.Absolute, out downstreamApi)
        || downstreamApi.Scheme != Uri.UriSchemeHttps)
    {
        throw new InvalidOperationException("Bff:DownstreamApi must be an absolute HTTPS URL.");
    }
}
var ticketStore = new InMemoryTicketStore();

builder.Services.AddSingleton<ITicketStore>(ticketStore);
builder.Services.AddHttpClient();
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolverChain.Insert(0, BffJsonContext.Default));
builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
var keyDirectory = configuration["DataProtection:KeyDirectory"];
if (!string.IsNullOrWhiteSpace(keyDirectory))
{
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keyDirectory));
}
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.Cookie.Name = "AspNetBffSample.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.SessionStore = ticketStore;
})
.AddOpenIdConnect(options =>
{
    options.Authority = issuer;
    options.ClientId = clientId;
    options.ClientSecret = clientSecret;
    options.ResponseType = "code";
    options.ResponseMode = "query";
    options.UsePkce = true;
    options.MapInboundClaims = false;
    options.SaveTokens = true;
    options.GetClaimsFromUserInfoEndpoint = false;
    options.CallbackPath = "/signin-oidc";
    options.SignedOutCallbackPath = "/signout-callback-oidc";
    options.Scope.Clear();
    foreach (var scope in scopes)
    {
        options.Scope.Add(scope);
    }
    options.TokenValidationParameters = new TokenValidationParameters
    {
        NameClaimType = "name",
        RoleClaimType = "role",
        ValidateIssuer = true,
        ValidIssuer = issuer,
        ValidateAudience = true,
        ValidAudience = clientId,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
    };
    options.Events.OnRedirectToIdentityProviderForSignOut = context =>
    {
        context.ProtocolMessage.PostLogoutRedirectUri =
            $"{publicOriginValue}/";
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToIdentityProvider = context =>
    {
        context.ProtocolMessage.RedirectUri = $"{publicOriginValue}{context.Options.CallbackPath}";
        return Task.CompletedTask;
    };
    options.Events.OnRemoteFailure = context =>
    {
        context.HandleResponse();
        context.Response.Redirect("/account/error");
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseHttpsRedirection();
app.UseAntiforgery();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", (HttpContext context, IAntiforgery antiforgery) =>
{
    var csrfToken = antiforgery.GetAndStoreTokens(context).RequestToken;
    return Results.Content($"""
    <!doctype html><html><head><meta charset="utf-8"><title>ASP.NET Core BFF 示例</title></head>
    <body><h1>ASP.NET Core BFF + IAM</h1>
    {(context.User.Identity?.IsAuthenticated == true
        ? $"<p>已登录：{System.Net.WebUtility.HtmlEncode(context.User.Identity.Name ?? context.User.FindFirstValue("sub") ?? "user")}</p><p><a href='/api/iam-userinfo'>读取 IAM UserInfo</a></p><p><a href='/api/downstream'>调用下游受保护 API</a></p><form method='post' action='/account/logout'><input type='hidden' name='__RequestVerificationToken' value='{System.Net.WebUtility.HtmlEncode(csrfToken ?? string.Empty)}'><button>退出登录</button></form>"
        : "<p>浏览器只持有 HttpOnly 会话 Cookie，令牌由 BFF 保管。</p><a href='/account/login'>使用 IAM SSO 登录</a>")}
    </body></html>
    """, "text/html");
});

app.MapGet("/account/login", () => Results.Challenge(
    new AuthenticationProperties { RedirectUri = "/" },
    [OpenIdConnectDefaults.AuthenticationScheme]));

app.MapGet("/account/error", () => Results.Content("<!doctype html><html><body><h1>IAM 登录未完成</h1><p>登录被取消或 IAM 返回了错误，请返回后重试。</p><a href='/'>返回首页</a></body></html>", "text/html"));

app.MapPost("/account/logout", async (HttpContext context, IAntiforgery antiforgery) =>
{
    try
    {
        await antiforgery.ValidateRequestAsync(context);
    }
    catch (AntiforgeryValidationException)
    {
        return Results.BadRequest();
    }

    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.SignOut(new AuthenticationProperties { RedirectUri = "/" }, [OpenIdConnectDefaults.AuthenticationScheme]);
});

app.MapGet("/api/session", (ClaimsPrincipal user) => Results.Ok(new BffSessionDto(
    user.Identity?.IsAuthenticated == true,
    user.Identity?.Name,
    user.FindFirstValue("sub")))).RequireAuthorization();

app.MapGet("/api/iam-userinfo", async (HttpContext context, IHttpClientFactory clients) =>
{
    var accessToken = await context.GetTokenAsync("access_token");
    if (string.IsNullOrWhiteSpace(accessToken))
    {
        return Results.Problem("No access token is available in the server session.", statusCode: StatusCodes.Status401Unauthorized);
    }

    using var request = new HttpRequestMessage(HttpMethod.Get, $"{issuer}/connect/userinfo");
    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    using var response = await clients.CreateClient().SendAsync(request, context.RequestAborted);
    var body = await response.Content.ReadAsStringAsync(context.RequestAborted);
    return Results.Content(body, response.Content.Headers.ContentType?.ToString() ?? "application/json", statusCode: (int)response.StatusCode);
}).RequireAuthorization();

app.MapGet("/api/downstream", async (HttpContext context, IHttpClientFactory clients) =>
{
    if (downstreamApi is null)
    {
        return Results.Problem("Bff:DownstreamApi is not configured.", statusCode: StatusCodes.Status501NotImplemented);
    }

    var accessToken = await context.GetTokenAsync("access_token");
    if (string.IsNullOrWhiteSpace(accessToken))
    {
        return Results.Problem("No access token is available in the server session.", statusCode: StatusCodes.Status401Unauthorized);
    }

    using var request = new HttpRequestMessage(HttpMethod.Get, downstreamApi);
    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    using var response = await clients.CreateClient().SendAsync(request, context.RequestAborted);
    var body = await response.Content.ReadAsStringAsync(context.RequestAborted);
    return Results.Content(body, response.Content.Headers.ContentType?.ToString() ?? "application/json", statusCode: (int)response.StatusCode);
}).RequireAuthorization();

app.Run();

sealed class InMemoryTicketStore : ITicketStore
{
    private readonly ConcurrentDictionary<string, AuthenticationTicket> _tickets = new(StringComparer.Ordinal);

    public Task RemoveAsync(string key) { _tickets.TryRemove(key, out _); return Task.CompletedTask; }
    public Task RenewAsync(string key, AuthenticationTicket ticket) { _tickets[key] = ticket; return Task.CompletedTask; }
    public Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        if (!_tickets.TryGetValue(key, out var ticket))
        {
            return Task.FromResult<AuthenticationTicket?>(null);
        }

        if (ticket.Properties.ExpiresUtc is { } expiresUtc && expiresUtc <= DateTimeOffset.UtcNow)
        {
            _tickets.TryRemove(key, out _);
            return Task.FromResult<AuthenticationTicket?>(null);
        }

        return Task.FromResult<AuthenticationTicket?>(ticket);
    }
    public Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var key = Guid.NewGuid().ToString("N");
        _tickets[key] = ticket;
        return Task.FromResult(key);
    }
}
