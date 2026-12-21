using Entity.IAMMod;
using IAMMod.Models.AuthorizationPolicyDtos;
using EntityFramework.AppDbFactory;
using IAMMod.Serialization;
using Perigon.PostgreSQL;
using Share.Constants;

namespace IAMMod.Managers;

/// <summary>Manager for user consent operations.</summary>
public class ConsentManager(
    AppDbFactory dbContextFactory,
    IUserContext userContext,
    ILogger<ConsentManager> logger
) : ManagerBase<DefaultDbContext, Authorization>(dbContextFactory, userContext, logger)
{
    public override Task<bool> HasPermissionAsync(Guid id) => Task.FromResult(_userContext.IsAdmin);

    /// <summary>Check if user has valid consent for the client and scopes.</summary>
    public async Task<bool> HasValidConsentAsync(string userId, Guid clientId, string requestedScopes, string? sessionId, AuthorizationPolicyDetailDto policy)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return false;
        }

        var requestedScopeList = requestedScopes
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var authorizations = await _dbContext.Authorizations
            .Where(item => item.SubjectId == userId
                && item.ClientId == clientId
                && item.Status == AuthorizationStatuses.Valid
                && (item.Type == AuthorizationTypes.Permanent || item.Type == AuthorizationTypes.AdHoc))
            .ToListAsync();

        foreach (var authorization in authorizations)
        {
            if (authorization.Type == AuthorizationTypes.Permanent && !policy.AllowPermanentConsent)
            {
                continue;
            }
            var metadata = ReadConsentMetadata(authorization);
            if (metadata is null || (policy.RequireConsent && metadata.ContainsKey("automatic")))
            {
                continue;
            }
            if (!IsUserConsent(metadata) && metadata.GetValueOrDefault("session_id") != sessionId)
            {
                continue;
            }

            if (authorization.ExpirationDate.HasValue
                && authorization.ExpirationDate.Value <= DateTimeOffset.UtcNow)
            {
                continue;
            }

            var grantedScopes = (authorization.Scopes ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (requestedScopeList.All(grantedScopes.Contains))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Create or update user consent.</summary>
    public async Task<Authorization> GrantConsentAsync(string userId, Guid clientId, string scopes, bool isPermanent, string? sessionId, AuthorizationPolicyDetailDto policy, bool automatic = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        isPermanent = isPermanent && policy.AllowPermanentConsent && !automatic;
        var metadata = new Dictionary<string, string> { ["session_id"] = sessionId };
        if (automatic)
        {
            metadata["automatic"] = "true";
        }
        else
        {
            metadata["user_consent"] = "true";
        }
        var properties = IamJson.Serialize(metadata);
        var authorizationType = isPermanent ? AuthorizationTypes.Permanent : AuthorizationTypes.AdHoc;
        var expirationDate = isPermanent ? (DateTimeOffset?)null : DateTimeOffset.UtcNow.AddDays(policy.ConsentDays);
        var existingAuths = await _dbContext.Authorizations
            .Where(item => item.SubjectId == userId
                && item.ClientId == clientId
                && item.Scopes == scopes
                && item.Status == AuthorizationStatuses.Valid
                && (item.Type == AuthorizationTypes.AdHoc || item.Type == AuthorizationTypes.Permanent))
            .ToListAsync();
        var existingAuth = existingAuths.FirstOrDefault(item =>
        {
            var previous = ReadConsentMetadata(item);
            return previous is not null && (automatic
                ? previous.ContainsKey("automatic") && previous.GetValueOrDefault("session_id") == sessionId
                : IsUserConsent(previous));
        });

        if (existingAuth is not null)
        {
            var updatedAt = DateTimeOffset.UtcNow;
            await _dbContext.Authorizations
                .Where(item => item.Id == existingAuth.Id && item.Status == AuthorizationStatuses.Valid)
                .ExecuteUpdateAsync(update => update
                    .Set(item => item.Type, authorizationType)
                    .Set(item => item.Properties, properties)
                    .Set(item => item.ExpirationDate, expirationDate)
                    .Set(item => item.UpdatedTime, updatedAt));
            existingAuth.Type = authorizationType;
            existingAuth.Properties = properties;
            existingAuth.ExpirationDate = expirationDate;
            existingAuth.UpdatedTime = updatedAt;
            return existingAuth;
        }

        var authorization = new Authorization
        {
            SubjectId = userId,
            ClientId = clientId,
            Type = authorizationType,
            Status = AuthorizationStatuses.Valid,
            Scopes = scopes,
            Properties = properties,
            CreationDate = DateTimeOffset.UtcNow,
            ExpirationDate = expirationDate,
        };
        await _dbContext.TransactionAsync(ct => _dbContext.Authorizations.InsertAsync(authorization, ct));
        return authorization;
    }

    // Legacy grants only promised consent within the original login session.
    private static bool IsUserConsent(Dictionary<string, string> metadata) =>
        metadata.GetValueOrDefault("user_consent") == "true" && !metadata.ContainsKey("automatic");

    private static Dictionary<string, string>? ReadConsentMetadata(Authorization authorization)
    {
        if (string.IsNullOrWhiteSpace(authorization.Properties))
        {
            return null;
        }

        return IamJson.DeserializeDictionary(authorization.Properties);
    }

    /// <summary>Revoke all valid consent grants for a client.</summary>
    public async Task<bool> RevokeConsentAsync(string userId, Guid clientId)
    {
        var revokedAt = DateTimeOffset.UtcNow;
        var count = await _dbContext.Authorizations
            .Where(item => item.SubjectId == userId
                && item.ClientId == clientId
                && item.Status == AuthorizationStatuses.Valid)
            .ExecuteUpdateAsync(update => update
                .Set(item => item.Status, AuthorizationStatuses.Revoked)
                .Set(item => item.UpdatedTime, revokedAt));
        return count > 0;
    }

    /// <summary>Get the user's active consent history with client details.</summary>
    public async Task<List<Authorization>> GetUserConsentsAsync(string userId)
    {
        var authorizations = await _dbContext.Authorizations
            .Where(item => item.SubjectId == userId
                && (item.Type == AuthorizationTypes.Permanent || item.Type == AuthorizationTypes.AdHoc)
                && item.Status == AuthorizationStatuses.Valid)
            .OrderByDescending(item => item.CreationDate)
            .ToListAsync();
        if (authorizations.Count == 0)
        {
            return authorizations;
        }

        var clientIds = authorizations.Select(item => item.ClientId).Distinct().ToArray();
        var clients = await _dbContext.Clients
            .Where(item => Enumerable.Contains(clientIds, item.Id))
            .ToListAsync();
        var clientsById = clients.ToDictionary(item => item.Id);
        foreach (var authorization in authorizations)
        {
            if (clientsById.TryGetValue(authorization.ClientId, out var client))
            {
                authorization.Client = client;
            }
        }
        return authorizations;
    }

    /// <summary>Revoke one authorization owned by the user.</summary>
    public async Task<bool> RevokeAuthorizationAsync(string userId, Guid authorizationId)
    {
        var revokedAt = DateTimeOffset.UtcNow;
        var count = await _dbContext.Authorizations
            .Where(item => item.Id == authorizationId
                && item.SubjectId == userId
                && item.Status == AuthorizationStatuses.Valid)
            .ExecuteUpdateAsync(update => update
                .Set(item => item.Status, AuthorizationStatuses.Revoked)
                .Set(item => item.UpdatedTime, revokedAt));
        return count > 0;
    }
}
