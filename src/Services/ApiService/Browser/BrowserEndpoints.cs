using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using IAMMod.Managers;
using IAMMod.Services;
using IAMMod.Models.AuthorizationPolicyDtos;
using IAMMod.Models.LoginSessionDtos;
using IAMMod.Models.OAuthDtos;
using IAMMod.Models.UserDtos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Share.Exceptions;
using SysClaimTypes = System.Security.Claims.ClaimTypes;

namespace ApiService.Browser;

public static class BrowserEndpoints
{
    private const string CookieScheme = CookieAuthenticationDefaults.AuthenticationScheme;

    public static IEndpointRouteBuilder MapBrowserEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var browser = endpoints.MapGroup("").ExcludeFromDescription();
        browser.MapGet("/Account/Login", LoginGet);
        browser.MapPost("/Account/Login", LoginPostAsync);
        browser.MapPost("/Account/AdLogin", LoginPostAsync).RequireRateLimiting("AdLogin");
        browser.MapGet("/Account/Mfa", MfaGet);
        browser.MapPost("/Account/Mfa", MfaPostAsync);
        browser.MapGet("/Account/Consent", ConsentGetAsync);
        browser.MapPost("/Account/Consent", ConsentPostAsync);
        browser.MapGet("/Account/Logout", LogoutGetAsync);
        browser.MapPost("/Account/Logout", LogoutPostAsync);
        browser.MapGet("/Account/LogoutSuccess", LogoutSuccessAsync);
        return endpoints;
    }

    private static async Task<IResult> LoginGet(HttpContext context, IAntiforgery antiforgery, ActiveDirectoryOptions directory, AuthorizationManager authorizationManager, SysConfigManager configManager, CancellationToken cancellationToken)
    {
        var token = antiforgery.GetAndStoreTokens(context).RequestToken ?? string.Empty;
        var returnUrl = context.Request.Query["returnUrl"].ToString();
        var client = await TryResolveAuthorizeClientAsync(returnUrl, authorizationManager);
        var clientName = GetDisplayName(client);
        var branding = await configManager.GetWebsiteAsync(cancellationToken);
        var ad = context.Request.Query["ad"].ToString();
        if (ad.Length > 0 && (!directory.Available || ad is not ("true" or "microsoft")))
        {
            return Html(BrowserHtml.Error(Share.Localizer.Message(Share.Localizer.BrowserDomainLoginInvalid)), StatusCodes.Status404NotFound);
        }
        return Html(BrowserHtml.Login(token, returnUrl, clientName, string.Empty, false, [], directory.Available, ad.Length > 0, branding));
    }

    private static async Task<IResult> LoginPostAsync(
        HttpContext context,
        IAntiforgery antiforgery,
        BrowserFlowState flowState,
        UserManager userManager,
        SessionManager sessionManager,
        ActiveDirectoryOptions directory,
        ActiveDirectoryService ad,
        AuthorizationManager authorizationManager,
        AuthorizationPolicyService policies,
        SysConfigManager configManager,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAntiforgeryAsync(context, antiforgery))
        {
            return Html(BrowserHtml.Error(Share.Localizer.Message(Share.Localizer.BrowserAntiforgeryInvalid)), StatusCodes.Status400BadRequest);
        }

        var form = await context.Request.ReadFormAsync(cancellationToken);
        var domainLogin = IsDomainLogin(context);
        var provider = form["provider"].ToString();
        if (domainLogin && (!directory.Available || provider is not ("" or "microsoft")))
        {
            return Html(BrowserHtml.Error(Share.Localizer.Message(Share.Localizer.BrowserDomainLoginInvalid)), StatusCodes.Status404NotFound);
        }
        if (!domainLogin && provider.Length > 0)
        {
            return Html(BrowserHtml.Error(Share.Localizer.Message(Share.Localizer.BrowserLoginProviderInvalid)), StatusCodes.Status400BadRequest);
        }
        var email = form["email"].ToString().Trim();
        var password = form["password"].ToString();
        var rememberMe = IsTrue(form["rememberMe"].ToString());
        var returnUrl = form["returnUrl"].ToString();
        var client = await TryResolveAuthorizeClientAsync(returnUrl, authorizationManager);
        var clientName = GetDisplayName(client);
        var branding = await configManager.GetWebsiteAsync(cancellationToken);
        var logger = loggerFactory.CreateLogger("ApiService.Browser.Login");
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(email))
        {
            errors.Add(Share.Localizer.Message(Share.Localizer.BrowserLoginUsernameRequired));
        }
        else if (email.Contains('@') && !IsEmail(email))
        {
            errors.Add(Share.Localizer.Message(Share.Localizer.BrowserLoginEmailInvalid));
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            errors.Add(Share.Localizer.Message(Share.Localizer.BrowserLoginPasswordRequired));
        }

        if (errors.Count > 0)
        {
            return LoginError(context, antiforgery, returnUrl, clientName, email, rememberMe, errors, branding);
        }

        try
        {
            var user = domainLogin
                ? await ad.AuthenticateAsync(email, password, cancellationToken)
                : await userManager.ValidateCredentialsAsync(email, password);
            if (user is null)
            {
                logger.LogWarning("Login rejected via {Provider}", domainLogin ? "AD" : "local");
                return LoginError(context, antiforgery, returnUrl, clientName, email, rememberMe, [Share.Localizer.Message(Localizer.IAM_InvalidEmailOrPassword)], branding);
            }

            if (user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow)
            {
                return LoginError(context, antiforgery, returnUrl, clientName, email, rememberMe, [Share.Localizer.Message(Share.Localizer.BrowserAccountLocked)], branding);
            }

            if (user.IsTwoFactorEnabled)
            {
                var pending = new PendingMfaState(user.Id, user.UserName, rememberMe, LocalReturnUrl(returnUrl), DateTimeOffset.UtcNow.AddMinutes(5), domainLogin);
                SetPendingMfaCookie(context, flowState.Protect(pending));
                return Results.Redirect("/Account/Mfa");
            }

            var sessionId = Guid.CreateVersion7().ToString();
            var policyForSession = await ResolveLoginPolicyAsync(client, policies);
            var expiresAt = GetSessionExpiration(policyForSession.SessionMinutes, policyForSession.RememberMeDays, rememberMe);
            await sessionManager.AddAsync(CreateSession(user.Id, sessionId, expiresAt, context), context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString());
            await SignInAsync(context, user, sessionId, rememberMe, expiresAt);
            return Results.Redirect(LocalReturnUrl(returnUrl) ?? "/");
        }
        catch (BusinessException exception)
        {
            if (domainLogin)
            {
                logger.LogWarning("Domain login rejected: {Reason}", exception.LanguageKey);
                return LoginError(context, antiforgery, returnUrl, clientName, email, rememberMe,
                    [exception.LanguageKey == "ActiveDirectoryUnavailable"
                        ? Share.Localizer.Message(Share.Localizer.BrowserActiveDirectoryUnavailable)
                        : Share.Localizer.Message(Share.Localizer.BrowserDomainLoginFailed)], branding);
            }
            logger.LogWarning(exception, "Login rejected for email {Email}", email);
            return LoginError(context, antiforgery, returnUrl, clientName, email, rememberMe, [Share.Localizer.Message(exception.LanguageKey)], branding);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Login failed for email {Email}", email);
            return LoginError(context, antiforgery, returnUrl, clientName, email, rememberMe, [Share.Localizer.Message(Share.Localizer.BrowserLoginFailed)], branding);
        }
    }

    private static async Task<IResult> MfaGet(HttpContext context, IAntiforgery antiforgery, BrowserFlowState flowState, SysConfigManager configManager, CancellationToken cancellationToken)
    {
        if (!TryGetPendingMfa(context, flowState, out var state))
        {
            return Results.Redirect(LoginUrl(context.Request.Query["returnUrl"].ToString()));
        }

        var token = antiforgery.GetAndStoreTokens(context).RequestToken ?? string.Empty;
        return Html(BrowserHtml.Mfa(token, state!, string.Empty, [], await configManager.GetWebsiteAsync(cancellationToken)));
    }

    private static async Task<IResult> MfaPostAsync(
        HttpContext context,
        ActiveDirectoryOptions directory,
        IAntiforgery antiforgery,
        BrowserFlowState flowState,
        UserManager userManager,
        SessionManager sessionManager,
        MfaManager mfaManager,
        AuthorizationManager authorizationManager,
        AuthorizationPolicyService policies,
        SysConfigManager configManager,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var branding = await configManager.GetWebsiteAsync(cancellationToken);
        if (!await ValidateAntiforgeryAsync(context, antiforgery))
        {
            return Html(BrowserHtml.Error(Share.Localizer.Message(Share.Localizer.BrowserAntiforgeryInvalid)), StatusCodes.Status400BadRequest);
        }

        var form = await context.Request.ReadFormAsync(cancellationToken);
        var code = form["code"].ToString().Trim();
        if (!TryGetPendingMfa(context, flowState, out var state))
        {
            return Results.Redirect(LoginUrl(null));
        }

        var token = antiforgery.GetAndStoreTokens(context).RequestToken ?? string.Empty;
        if (string.IsNullOrWhiteSpace(code))
        {
            return Html(BrowserHtml.Mfa(token, state!, code, [Share.Localizer.Message(Share.Localizer.BrowserMfaCodeRequired)], branding));
        }

        var logger = loggerFactory.CreateLogger("ApiService.Browser.Mfa");
        try
        {
            if (!await mfaManager.VerifyLoginChallengeAsync(state!.UserId, code))
            {
                return Html(BrowserHtml.Mfa(token, state, code, [Share.Localizer.Message(Share.Localizer.BrowserMfaCodeInvalid)], branding));
            }

            if (!flowState.TryConsume(context.Request.Cookies[BrowserFlowState.PendingMfaCookieName], out var consumedState))
            {
                DeletePendingMfaCookie(context);
                return Html(BrowserHtml.Error(Share.Localizer.Message(Share.Localizer.BrowserMfaExpired)), StatusCodes.Status400BadRequest);
            }

            state = consumedState;
            var user = await userManager.GetDetailAsync(state.UserId);
            if (user is null || user.LockoutEnd > DateTimeOffset.UtcNow || (state.IsDomainLogin && !directory.Available))
            {
                DeletePendingMfaCookie(context);
                return Results.Redirect(LoginUrl(state.ReturnUrl));
            }

            var sessionId = Guid.CreateVersion7().ToString();
            var client = await TryResolveAuthorizeClientAsync(state.ReturnUrl, authorizationManager);
            var sessionPolicy = await ResolveLoginPolicyAsync(client, policies);
            var sessionExpiresAt = GetSessionExpiration(
                sessionPolicy.SessionMinutes,
                sessionPolicy.RememberMeDays,
                state.RememberMe);
            await sessionManager.AddAsync(CreateSession(user.Id, sessionId, sessionExpiresAt, context), context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString());
            await SignInAsync(context, user, sessionId, state.RememberMe, sessionExpiresAt);
            DeletePendingMfaCookie(context);
            return Results.Redirect(state.ReturnUrl ?? "/");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "MFA verification failed for user {UserId}", state!.UserId);
            return Html(BrowserHtml.Mfa(token, state, code, [Share.Localizer.Message(Share.Localizer.BrowserMfaFailed)], branding));
        }
    }

    private static async Task<IResult> ConsentGetAsync(
        HttpContext context,
        IAntiforgery antiforgery,
        ClientManager clientManager,
        ScopeManager scopeManager,
        AuthorizationPolicyService policies,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var principal = await CookiePrincipalAsync(context);
        if (principal is null)
        {
            return Results.Redirect(LoginUrl(context.Request.Path + context.Request.QueryString));
        }

        var form = ReadConsentForm(context.Request.Query, false);
        var userName = principal.FindFirst(SysClaimTypes.Name)?.Value ?? "Unknown User";
        var token = antiforgery.GetAndStoreTokens(context).RequestToken ?? string.Empty;
        var scopes = await LoadScopesAsync(form.Scope, scopeManager, loggerFactory.CreateLogger("ApiService.Browser.Consent"), cancellationToken);
        var allowPermanent = false;
        int? consentDays = null;
        var clientName = string.Empty;
        string? description = null;
        try
        {
            var client = await clientManager.FindEntityAsync(clientItem => clientItem.ClientIdentifier == form.ClientId);
            if (client is not null)
            {
                clientName = GetDisplayName(client) ?? string.Empty;
                description = client.Description;
                var policy = await policies.ResolveAsync(client);
                allowPermanent = policy.AllowPermanentConsent;
                consentDays = policy.ConsentDays;
            }
        }
        catch (Exception exception)
        {
            loggerFactory.CreateLogger("ApiService.Browser.Consent").LogWarning(exception, "Failed to load client {ClientId}", form.ClientId);
        }

        return Html(BrowserHtml.Consent(token, clientName, description, userName, scopes, form, allowPermanent, consentDays, []));
    }

    private static async Task<IResult> ConsentPostAsync(
        HttpContext context,
        IAntiforgery antiforgery,
        AuthorizationManager authorizationManager,
        ConsentManager consentManager,
        AuthorizationPolicyService policies,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAntiforgeryAsync(context, antiforgery))
        {
            return Html(BrowserHtml.Error(Share.Localizer.Message(Share.Localizer.BrowserAntiforgeryInvalid)), StatusCodes.Status400BadRequest);
        }

        var principal = await CookiePrincipalAsync(context);
        if (principal is null)
        {
            return Results.Redirect(LoginUrl(null));
        }

        var formValues = await context.Request.ReadFormAsync(cancellationToken);
        var form = ReadConsentForm(formValues, IsTrue(formValues["rememberConsent"].ToString()));
        var userId = principal.FindFirst(SysClaimTypes.NameIdentifier)?.Value ?? principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Results.Redirect(LoginUrl(null));
        }


        try
        {
            var (valid, _, client, detail) = await authorizationManager.ValidateAuthorizationRequestAsync(new AuthorizeRequestDto
            {
                ClientId = form.ClientId,
                RedirectUri = form.RedirectUri ?? string.Empty,
                ResponseType = form.ResponseType ?? string.Empty,
                Scope = form.Scope,
                CodeChallenge = form.CodeChallenge,
                CodeChallengeMethod = form.CodeChallengeMethod,
                State = form.State,
                Nonce = form.Nonce,
            });
            if (!valid || client is null)
            {
                return Html(BrowserHtml.Error(detail ?? Share.Localizer.Message(Share.Localizer.BrowserAuthorizationRequestInvalid)), StatusCodes.Status400BadRequest);
            }

            if (string.Equals(formValues["action"], "deny", StringComparison.OrdinalIgnoreCase))
            {
                return Results.Redirect(BuildDeniedRedirect(form.RedirectUri, form.State));
            }

            var sessionId = principal.FindFirst(JwtRegisteredClaimNames.Sid)?.Value;
            await consentManager.GrantConsentAsync(userId, client.Id, form.Scope, form.RememberConsent, sessionId, await policies.ResolveAsync(client));
            return Results.Redirect(BuildAuthorizeUrl(form));
        }
        catch (Exception exception)
        {
            loggerFactory.CreateLogger("ApiService.Browser.Consent").LogError(exception, "Error processing consent");
            return Html(BrowserHtml.Error(Share.Localizer.Message(Share.Localizer.BrowserConsentFailed)), StatusCodes.Status500InternalServerError);
        }
    }

    private static async Task<IResult> LogoutGetAsync(HttpContext context, IAntiforgery antiforgery, ClientManager clientManager, SysConfigManager configManager, CancellationToken cancellationToken)
    {
        var principal = await CookiePrincipalAsync(context);
        var token = antiforgery.GetAndStoreTokens(context).RequestToken ?? string.Empty;
        var form = ReadLogoutForm(context.Request.Query);
        var redirect = await GetLogoutRedirectAsync(clientManager, form, context.RequestAborted);
        form = form with { PostLogoutRedirectUri = redirect is null ? null : form.PostLogoutRedirectUri };
        return Html(BrowserHtml.Logout(token, principal?.FindFirst(SysClaimTypes.Name)?.Value, form, await configManager.GetWebsiteAsync(cancellationToken)));
    }

    private static async Task<IResult> LogoutPostAsync(
        HttpContext context,
        IAntiforgery antiforgery,
        ClientManager clientManager,
        SessionManager sessionManager,
        TokenManager tokenManager,
        BackChannelLogoutService backChannel,
        SysConfigManager configManager,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAntiforgeryAsync(context, antiforgery))
        {
            return Html(BrowserHtml.Error(Share.Localizer.Message(Share.Localizer.BrowserAntiforgeryInvalid)), StatusCodes.Status400BadRequest);
        }

        var formValues = await context.Request.ReadFormAsync(cancellationToken);
        var principal = await CookiePrincipalAsync(context);
        var form = ReadLogoutForm(formValues);
        try
        {
            var sid = principal?.FindFirst(JwtRegisteredClaimNames.Sid)?.Value;
            var userIdValue = principal?.FindFirst(SysClaimTypes.NameIdentifier)?.Value ?? principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            if (!string.IsNullOrWhiteSpace(sid) && Guid.TryParse(userIdValue, out var userId))
            {
                var ip = context.Connection.RemoteIpAddress?.ToString();
                var agent = context.Request.Headers.UserAgent.ToString();
                var session = await sessionManager.GetBySessionIdAsync(sid);
                if (session is not null && session.UserId == userId)
                {
                    await sessionManager.RevokeSessionAsync(session.Id, userId.ToString(), ip, agent);
                }
                await tokenManager.RevokeAuthorizationChainAsync(userId, sid, ip, agent);
                await backChannel.NotifyAsync(userId, sid);
            }

            await context.SignOutAsync(CookieScheme);
            var redirect = await GetLogoutRedirectAsync(clientManager, form, cancellationToken);
            return string.IsNullOrWhiteSpace(redirect)
                ? Html(BrowserHtml.Success("您已安全登出。", await configManager.GetWebsiteAsync(cancellationToken)))
                : Results.Redirect(redirect);
        }
        catch (Exception exception)
        {
            loggerFactory.CreateLogger("ApiService.Browser.Logout").LogError(exception, "Error during logout");
            return Html(BrowserHtml.Error(Share.Localizer.Message(Share.Localizer.BrowserLogoutFailed)), StatusCodes.Status500InternalServerError);
        }
    }

    private static bool IsDomainLogin(HttpContext context) =>
        context.Request.Path.Equals("/Account/AdLogin", StringComparison.OrdinalIgnoreCase)
        || context.Request.Path.Equals("/Account/AdLogin/", StringComparison.OrdinalIgnoreCase);

    private static DateTimeOffset GetSessionExpiration(int sessionMinutes, int rememberMeDays, bool rememberMe)
    {
        return rememberMe ? DateTimeOffset.UtcNow.AddDays(rememberMeDays) : DateTimeOffset.UtcNow.AddMinutes(sessionMinutes);
    }

    private static IResult LoginError(HttpContext context, IAntiforgery antiforgery, string? returnUrl, string? clientName, string email, bool rememberMe, IReadOnlyList<string> errors, IAMMod.Models.SysConfigDtos.WebsiteSettingsDto branding)
    {
        var token = antiforgery.GetAndStoreTokens(context).RequestToken ?? string.Empty;
        var directory = context.RequestServices.GetRequiredService<ActiveDirectoryOptions>();
        return Html(BrowserHtml.Login(token, returnUrl, clientName, email, rememberMe, errors,
            directory.Available, IsDomainLogin(context), branding), StatusCodes.Status400BadRequest);
    }

    private static async Task<bool> ValidateAntiforgeryAsync(HttpContext context, IAntiforgery antiforgery)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(context);
            return true;
        }
        catch (AntiforgeryValidationException)
        {
            return false;
        }
    }

    private static async Task<ClaimsPrincipal?> CookiePrincipalAsync(HttpContext context)
    {
        var result = await context.AuthenticateAsync(CookieScheme);
        return result.Succeeded ? result.Principal : null;
    }

    private static async Task SignInAsync(HttpContext context, UserDetailDto user, string sessionId, bool rememberMe, DateTimeOffset expiresAt)
    {
        var claims = new List<Claim>
        {
            new(SysClaimTypes.NameIdentifier, user.Id.ToString()),
            new(SysClaimTypes.Name, user.UserName),
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Sid, sessionId),
        };
        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            claims.Add(new Claim(SysClaimTypes.Email, user.Email));
        }

        await context.SignInAsync(CookieScheme, new ClaimsPrincipal(new ClaimsIdentity(claims, CookieScheme)), new AuthenticationProperties { IsPersistent = rememberMe, ExpiresUtc = expiresAt });
    }

    private static LoginSessionAddDto CreateSession(Guid userId, string sessionId, DateTimeOffset expiresAt, HttpContext context) => new()
    {
        UserId = userId,
        SessionId = sessionId,
        IpAddress = context.Connection.RemoteIpAddress?.ToString(),
        UserAgent = context.Request.Headers.UserAgent.ToString(),
        DeviceInfo = context.Request.Headers.UserAgent.ToString(),
        ExpirationTime = expiresAt,
    };

    private static bool TryGetPendingMfa(HttpContext context, BrowserFlowState flowState, out PendingMfaState? state)
    {
        var found = flowState.TryUnprotect(context.Request.Cookies[BrowserFlowState.PendingMfaCookieName], out state);
        if (!found)
        {
            DeletePendingMfaCookie(context);
        }

        return found;
    }

    private static void SetPendingMfaCookie(HttpContext context, string value) => context.Response.Cookies.Append(BrowserFlowState.PendingMfaCookieName, value, new CookieOptions { HttpOnly = true, IsEssential = true, SameSite = SameSiteMode.Lax, Secure = context.Request.IsHttps, MaxAge = TimeSpan.FromMinutes(5), Path = "/" });

    private static void DeletePendingMfaCookie(HttpContext context) => context.Response.Cookies.Delete(BrowserFlowState.PendingMfaCookieName, new CookieOptions { Path = "/" });

    private static string? LocalReturnUrl(string? value) => IsLocalUrl(value) ? value : null;

    private static bool IsLocalUrl(string? value) => !string.IsNullOrWhiteSpace(value) && value.StartsWith('/') && !value.StartsWith("//") && !value.StartsWith("/\\");

    private static string LoginUrl(string? returnUrl) => string.IsNullOrWhiteSpace(returnUrl) ? "/Account/Login" : Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString("/Account/Login", "returnUrl", returnUrl);

    private static string? GetDisplayName(Client? client) =>
        client is null || string.IsNullOrWhiteSpace(client.DisplayName)
            || string.Equals(client.DisplayName.Trim(), client.ClientIdentifier, StringComparison.OrdinalIgnoreCase)
            ? null : client.DisplayName;

    private static async Task<IResult> LogoutSuccessAsync(SysConfigManager configManager, CancellationToken cancellationToken) =>
        Results.Content(BrowserHtml.Success("您已安全登出。", await configManager.GetWebsiteAsync(cancellationToken)), "text/html; charset=utf-8");

    private static Task<AuthorizationPolicyDetailDto> ResolveLoginPolicyAsync(Client? client, AuthorizationPolicyService policies)
        => client is null ? policies.ResolveAsync((Guid?)null) : policies.ResolveAsync(client);

    private static async Task<Client?> TryResolveAuthorizeClientAsync(
        string? returnUrl,
        AuthorizationManager authorizationManager)
    {
        if (returnUrl is null || !returnUrl.StartsWith("/connect/authorize?", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(returnUrl[returnUrl.IndexOf('?')..]);
        var request = new AuthorizeRequestDto
        {
            ClientId = query.GetValueOrDefault(OpenIdConnectParameterNames.ClientId).ToString(),
            RedirectUri = query.GetValueOrDefault(OpenIdConnectParameterNames.RedirectUri).ToString(),
            ResponseType = query.GetValueOrDefault(OpenIdConnectParameterNames.ResponseType).ToString(),
            Scope = query.GetValueOrDefault(OpenIdConnectParameterNames.Scope).ToString(),
            State = query.GetValueOrDefault(OpenIdConnectParameterNames.State).ToString(),
            CodeChallenge = query.GetValueOrDefault("code_challenge").ToString(),
            CodeChallengeMethod = query.GetValueOrDefault("code_challenge_method").ToString(),
            ResponseMode = query.GetValueOrDefault("response_mode").ToString(),
            Nonce = query.GetValueOrDefault(OpenIdConnectParameterNames.Nonce).ToString(),
            Prompt = query.GetValueOrDefault(OpenIdConnectParameterNames.Prompt).ToString(),
        };

        if (string.IsNullOrWhiteSpace(request.ClientId)
            || string.IsNullOrWhiteSpace(request.RedirectUri)
            || string.IsNullOrWhiteSpace(request.ResponseType))
        {
            return null;
        }

        var (isValid, _, client, _) = await authorizationManager.ValidateAuthorizationRequestAsync(request);
        return isValid ? client : null;
    }

    private static ConsentForm ReadConsentForm(IEnumerable<KeyValuePair<string, Microsoft.Extensions.Primitives.StringValues>> values, bool rememberConsent)
    {
        var query = values.ToDictionary(item => item.Key, item => item.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        return new ConsentForm(
            Get(query, "client_id") ?? string.Empty,
            Get(query, "scope") ?? string.Empty,
            Get(query, "state"), Get(query, "nonce"), Get(query, "code_challenge"), Get(query, "code_challenge_method"), Get(query, "redirect_uri"), Get(query, "response_type"), rememberConsent);
    }

    private static LogoutForm ReadLogoutForm(IEnumerable<KeyValuePair<string, Microsoft.Extensions.Primitives.StringValues>> values)
    {
        var query = values.ToDictionary(item => item.Key, item => item.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        return new LogoutForm(Get(query, "post_logout_redirect_uri"), Get(query, "state"), Get(query, "id_token_hint"));
    }

    private static string? Get(IReadOnlyDictionary<string, string> values, string key) => values.TryGetValue(key, out var value) ? value : null;

    private static async Task<List<ScopeViewModel>> LoadScopesAsync(string scopeValue, ScopeManager scopeManager, ILogger logger, CancellationToken cancellationToken)
    {
        var scopes = new List<ScopeViewModel>();
        foreach (var scopeName in scopeValue.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var scope = await scopeManager.FindEntityAsync(item => item.Name == scopeName);
                scopes.Add(new ScopeViewModel(scopeName, scope?.DisplayName ?? scopeName, scope?.Description ?? DefaultScopeDescription(scopeName), scope?.Required ?? scopeName == OpenIdConnectScope.OpenId));
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Failed to load scope {Scope}", scopeName);
                scopes.Add(new ScopeViewModel(scopeName, scopeName, DefaultScopeDescription(scopeName), scopeName == OpenIdConnectScope.OpenId));
            }
        }

        return scopes;
    }

    private static string DefaultScopeDescription(string scopeName) => scopeName switch
    {
        OpenIdConnectScope.OpenId => "您的基本身份标识",
        "profile" => "您的基本个人信息（姓名等）",
        OpenIdConnectScope.Email => "您的电子邮箱地址",
        OpenIdConnectScope.Phone => "您的电话号码",
        OpenIdConnectScope.Address => "您的地址信息",
        OpenIdConnectScope.OfflineAccess => "在您离线时访问您的数据",
        _ => $"访问 {scopeName} 资源的权限",
    };

    private static string BuildAuthorizeUrl(ConsentForm form)
    {
        var values = new Dictionary<string, string?>
        {
            [OpenIdConnectParameterNames.ClientId] = form.ClientId,
            [OpenIdConnectParameterNames.Scope] = form.Scope,
            [OpenIdConnectParameterNames.ResponseType] = form.ResponseType,
            [OpenIdConnectParameterNames.RedirectUri] = form.RedirectUri,
            [OpenIdConnectParameterNames.State] = form.State,
            [OpenIdConnectParameterNames.Nonce] = form.Nonce,
            ["code_challenge"] = form.CodeChallenge,
            ["code_challenge_method"] = form.CodeChallengeMethod,
            ["consent_granted"] = "true",
        };
        return Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString("/connect/authorize", values);
    }

    private static string BuildDeniedRedirect(string? redirectUri, string? state)
    {
        if (string.IsNullOrWhiteSpace(redirectUri))
        {
            return "/Account/Consent";
        }

        return Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(redirectUri, new Dictionary<string, string?> { ["error"] = "access_denied", ["error_description"] = Share.Localizer.Message(Share.Localizer.IAM_OAuthAccessDenied), ["state"] = state });
    }

    private static async Task<string?> GetLogoutRedirectAsync(ClientManager clientManager, LogoutForm form, CancellationToken cancellationToken)
    {
        var redirectUri = form.PostLogoutRedirectUri;
        if (string.IsNullOrWhiteSpace(redirectUri))
        {
            return null;
        }

        if (!await clientManager.IsPostLogoutRedirectAllowedAsync(null, redirectUri, cancellationToken))
        {
            return null;
        }

        return string.IsNullOrWhiteSpace(form.State)
            ? redirectUri
            : Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(redirectUri, "state", form.State);
    }

    private static bool IsTrue(string value) => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) || value == "1" || string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);

    private static bool IsEmail(string value)
    {
        try
        {
            return new System.Net.Mail.MailAddress(value).Address.Equals(value, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static IResult Html(string content, int statusCode = StatusCodes.Status200OK) => Results.Content(content, "text/html; charset=utf-8", System.Text.Encoding.UTF8, statusCode);
}
