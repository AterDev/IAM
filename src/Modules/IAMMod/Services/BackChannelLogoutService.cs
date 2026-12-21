using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EntityFramework.AppDbFactory;
using IAMMod.Managers;
using IAMMod.Serialization;


namespace IAMMod.Services;

/// <summary>Delivers the signed OIDC Back-Channel Logout Token to clients.</summary>
public sealed class BackChannelLogoutService(
    AppDbFactory dbContextFactory,
    SigningKeyManager signingKeys,
    OAuthService oauth,

    IHttpClientFactory httpClients,
    ILogger<BackChannelLogoutService> logger)
{
    private const string LogoutEvents = """{"http://schemas.openid.net/event/backchannel-logout":{}}""";

    public async Task NotifyAsync(Guid userId, string sessionId)
    {
        // A disconnected browser must not cancel delivery or delay local sign-out indefinitely.
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        try
        {
            await SendAsync(userId, sessionId, deadline.Token);
        }
        catch (Exception error)
        {
            logger.LogError(error, "Back-channel logout delivery failed after IAM session revocation");
        }
    }

    private async Task SendAsync(Guid userId, string sessionId, CancellationToken cancellationToken)
    {
        var subject = userId.ToString();
        await using var db = dbContextFactory.CreateDbContext();
        var authorizations = await db.Authorizations
            .Where(authorization => authorization.SubjectId == subject
                && (authorization.Type == AuthorizationTypes.Permanent || authorization.Type == AuthorizationTypes.AdHoc
                    || authorization.Type == AuthorizationTypes.Code)
                && authorization.Properties != null)
            .Include(authorization => authorization.Client)
            .ToListAsync(cancellationToken);
        var recipients = authorizations
            // A remembered grant can originate in another session. Each code records its own sid.
            .Where(authorization => IamJson.DeserializeDictionary(authorization.Properties!)?
                .GetValueOrDefault(authorization.Type == AuthorizationTypes.Code ? "sid" : "session_id") == sessionId)
            .Select(authorization => authorization.Client)
            .Where(client => client is { Type: ClientType.Confidential, BackChannelLogoutUri: not null })
            .DistinctBy(client => client.Id)
            .ToList();

        if (recipients.Count == 0) return;
        var key = await signingKeys.GetActiveSigningKeyAsync(cancellationToken);
        if (key is null) throw new InvalidOperationException("Missing logout signing key.");

        using var client = httpClients.CreateClient(nameof(BackChannelLogoutService));
        await Parallel.ForEachAsync(recipients, new ParallelOptions
        {
            CancellationToken = cancellationToken,
            MaxDegreeOfParallelism = 8,
        }, async (recipient, ct) =>
        {
            var clientId = recipient.ClientIdentifier;
            if (!Uri.TryCreate(recipient.BackChannelLogoutUri, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Fragment))
            {
                logger.LogWarning("Invalid back-channel logout URI for {ClientId}", clientId);
                return;
            }

            var events = new Claim("events", LogoutEvents, JsonClaimValueTypes.Json);
            var token = oauth.GenerateToken(
                [
                    new Claim(JwtRegisteredClaimNames.Sub, subject),
                    new Claim(JwtRegisteredClaimNames.Sid, sessionId),
                    new Claim(JwtRegisteredClaimNames.Aud, clientId),
                    events,
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                ], key, 300, includeDefaultAudience: false, type: "logout+jwt");
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, uri)
                {
                    Content = new FormUrlEncodedContent([new KeyValuePair<string, string>("logout_token", token)]),
                };
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("Back-channel logout for {ClientId} returned {StatusCode}", clientId, response.StatusCode);
                }
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                logger.LogWarning(exception, "Back-channel logout notification failed for {ClientId}", clientId);
            }
        });
    }
}
