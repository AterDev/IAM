using IAMMod.Managers;
using IAMMod.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ServiceDefaults.Middleware;
using Share.Constants;
using System.IdentityModel.Tokens.Jwt;
using System.ComponentModel;
using System.Net;
using SysClaimTypes = System.Security.Claims.ClaimTypes;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;

namespace IAMMod;

public static class ModuleExtensions
{
    /// <summary>
    /// 注册 IAMMod 模块服务，包括密钥管理与 OAuth 核心逻辑
    /// </summary>
    [DisplayName("Perigon::IAMMod")]
    [Description("注册 IAMMod 模块服务，包括密钥管理与 OAuth 核心逻辑")]
    public static IHostApplicationBuilder AddIAMMod(this IHostApplicationBuilder builder)
    {
        var directory = new ActiveDirectoryOptions();
        builder.Configuration.GetSection("Authentication:ActiveDirectory").Bind(directory);
        builder.Services.AddSingleton(directory);
        builder.Services.AddScoped<ActiveDirectoryService>();
        builder.Services.AddScoped<AuthorizationPolicyService>();
        builder.Services.AddScoped<SysConfigManager>();
        builder.Services.AddScoped<OAuthService>();
        builder.Services.AddHttpClient(nameof(BackChannelLogoutService), client => client.Timeout = TimeSpan.FromSeconds(5))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        builder.Services.AddScoped<BackChannelLogoutService>();
        builder.Services.AddScoped<PermissionManager>();
        builder.Services.AddSingleton<Func<DefaultDbContext, CancellationToken, Task>>(sp =>
        {
            var configuration = sp.GetRequiredService<IConfiguration>();
            var hostEnvironment = sp.GetRequiredService<IHostEnvironment>();
            var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("IAMMod.InitModule");
            return (context, cancellationToken) =>
                InitModule.InitializeAsync(context, configuration, hostEnvironment, logger, cancellationToken);
        });
        builder.AddModServices();
        return builder;
    }

    private static IHostApplicationBuilder AddModServices(this IHostApplicationBuilder builder)
    {
        builder.Services.Configure<RiskControlOption>(builder.Configuration.GetSection(RiskControlOption.ConfigPath));

        builder.Services.AddScoped<RiskControlService>();
        builder.Services.AddScoped<SessionValidationService>();
        builder.Services.AddScoped<MfaTotpService>();
        builder.Services.AddCors(options =>
        {
            var origins = builder.Configuration.GetSection("Cors").GetSection("AllowedOrigins").Get<string[]>() ?? [];
            var allowWildcardSubdomains = builder.Configuration.GetSection("Cors").GetValue<bool>("AllowedSubdomains");

            options.AddPolicy(AppConst.Default, policy =>
            {
                if (origins.Length == 0)
                {
                    policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
                    return;
                }

                policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
                if (allowWildcardSubdomains)
                {
                    policy.SetIsOriginAllowedToAllowWildcardSubdomains();
                }
            });
        });

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("AdLogin", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
            options.AddPolicy(WebConst.TokenEndpoint, context =>
            {
                var remoteIpAddress = context.Connection.RemoteIpAddress;
                if (remoteIpAddress == null || IPAddress.IsLoopback(remoteIpAddress))
                {
                    return RateLimitPartition.GetNoLimiter("loopback-token");
                }

                var partitionKey = remoteIpAddress.ToString();

                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromSeconds(30),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0,
                    });
            });

            options.AddPolicy(WebConst.DeviceEndpoint, context =>
            {
                var remoteIpAddress = context.Connection.RemoteIpAddress;
                if (remoteIpAddress == null || IPAddress.IsLoopback(remoteIpAddress))
                {
                    return RateLimitPartition.GetNoLimiter("loopback-device");
                }

                var partitionKey = remoteIpAddress.ToString();

                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromSeconds(30),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0,
                    });
            });
        });

        builder.Services.AddAuthentication(options =>
        {
            // 对于 API 默认使用 JWT
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            // 但对于 Razor Pages 使用 Cookie
            options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        })
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme)
            .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
            {
                options.LoginPath = "/Account/Login";
                options.LogoutPath = "/Account/Logout";
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.ExpireTimeSpan = TimeSpan.FromDays(1);
                options.SlidingExpiration = true;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = builder.Environment.IsProduction() && UsesHttps(builder.Configuration)
                    ? CookieSecurePolicy.Always
                    : CookieSecurePolicy.SameAsRequest;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Events = new CookieAuthenticationEvents
                {
                    OnValidatePrincipal = async context =>
                    {
                        var sid = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sid)?.Value;
                        if (!TryGetUserId(context.Principal, out var userId))
                        {
                            return;
                        }

                        if (string.IsNullOrWhiteSpace(sid))
                        {
                            return;
                        }

                        var sessionValidationService = context.HttpContext.RequestServices.GetRequiredService<SessionValidationService>();
                        var valid = await sessionValidationService.ValidateAsync(userId, sid, context.HttpContext.RequestAborted);
                        if (!valid)
                        {
                            context.RejectPrincipal();
                            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                        }
                    }
                };
            });

        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(WebConst.AdminUser, policy =>
            {
                policy.RequireRole(WebConst.AdminUser, WebConst.SuperAdmin);
            });
        builder.Services.AddLocalizer();
        builder.Services.AddThirdAuthentication(builder.Configuration);
        builder.Services.AddSingleton<SigningKeyResolver>();
        builder.Services.AddSingleton<IConfigureOptions<JwtBearerOptions>>(sp =>
            new ConfigureNamedOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var jwtOption = sp.GetRequiredService<IOptions<JwtOption>>().Value;
                var configuration = sp.GetRequiredService<IConfiguration>();
                var issuer = configuration["Authentication:Issuer"]
                    ?? configuration[$"{JwtOption.ConfigPath}:ValidIssuer"];

                if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(jwtOption.ValidAudiences))
                {
                    throw new InvalidOperationException("未找到有效的Jwt配置");
                }

                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    IssuerSigningKeyResolver = (token, securityToken, keyId, parameters) =>
                    {
                        // Auth center validates tokens it issued: use local DB-cached signing keys.
                        var resolver = sp.GetRequiredService<SigningKeyResolver>();
                        return resolver.Resolve(keyId);
                    },

                    ValidIssuer = issuer,
                    ValidAudience = jwtOption.ValidAudiences,
                    ValidateIssuer = true,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ValidateIssuerSigningKey = true,
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var sid = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sid)?.Value;

                        if (string.IsNullOrWhiteSpace(sid) &&
                            context.Principal?.FindFirst("gty")?.Value is GrantTypes.ClientCredentials or GrantTypes.DeviceCode)
                        {
                            return;
                        }

                        if (!TryGetUserId(context.Principal, out var userId) || string.IsNullOrWhiteSpace(sid))
                        {
                            context.Fail("session_revoked");
                            return;
                        }

                        var sessionValidationService = context.HttpContext.RequestServices.GetRequiredService<SessionValidationService>();
                        var valid = await sessionValidationService.ValidateAsync(userId, sid, context.HttpContext.RequestAborted);
                        if (!valid)
                        {
                            context.Fail("session_revoked");
                        }
                    },
                    OnChallenge = context =>
                    {
                        if (!string.Equals(context.AuthenticateFailure?.Message, "session_revoked", StringComparison.Ordinal))
                        {
                            return Task.CompletedTask;
                        }

                        context.HandleResponse();
                        return GlobalExceptionMiddleware.WriteErrorAsync(context.HttpContext,
                            StatusCodes.Status401Unauthorized, Localizer.Message(Localizer.SessionRevokedMessage));
                    }
                };
            })
        );
        return builder;
    }

    public static WebApplication UseIAMModServices(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseRouting();

        if (app.Environment.IsProduction())
        {
            app.UseWhen(_ => UsesHttps(app.Configuration), branch =>
            {
                branch.UseHsts();
                branch.UseHttpsRedirection();
            });
        }

        app.UseCors(AppConst.Default);
        app.UseStaticFiles();
        app.UseRequestLocalization();
        app.UseMiddleware<GlobalExceptionMiddleware>();
        app.UseStatusCodePages(page => GlobalExceptionMiddleware.WriteEmptyErrorAsync(page.HttpContext));
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapDefaultEndpoints();
        app.MapFallbackToFile("index.html");
        return app;
    }

    private static bool UsesHttps(IConfiguration configuration) =>
        configuration["Authentication:Issuer"]?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) == true;

    private static bool TryGetUserId(System.Security.Claims.ClaimsPrincipal? principal, out Guid userId)
    {
        var userIdClaim = principal?.FindFirst(SysClaimTypes.NameIdentifier)?.Value
            ?? principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        return Guid.TryParse(userIdClaim, out userId) && userId != Guid.Empty;
    }
}
