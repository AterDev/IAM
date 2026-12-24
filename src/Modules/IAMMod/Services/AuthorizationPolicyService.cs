using IAMMod.Managers;
using IAMMod.Models.AuthorizationPolicyDtos;
using Microsoft.AspNetCore.Http;
using Share.Exceptions;

namespace IAMMod.Services;

public sealed class AuthorizationPolicyService(DefaultDbContext db, AuditLogManager audit)
{
    internal static readonly Guid DefaultsId = new("a1120000-0000-4000-8000-000000000011");
    private AuthorizationPolicyDetailDto? _defaults;

    public async Task<AuthorizationPolicyDetailDto> ResolveAsync(Client client)
        => Merge(Overrides(client), await DefaultsAsync());

    public async Task<AuthorizationPolicyDetailDto> ResolveAsync(Guid? clientId)
        => clientId.HasValue
            ? (await ReadAsync(clientId))?.Effective
                ?? throw new BusinessException(Localizer.ClientNotFound, StatusCodes.Status404NotFound)
            : await DefaultsAsync();

    public async Task<AuthorizationPolicyItemDto?> ReadAsync(Guid? clientId)
    {
        var defaults = await DefaultsAsync();
        if (!clientId.HasValue)
        {
            return new(ToValues(defaults), defaults, defaults);
        }
        var id = clientId.Value;
        var client = await db.Clients.Where(x => x.Id == id).FirstOrDefaultAsync();
        if (client is null)
        {
            return null;
        }
        var values = Overrides(client);
        return new(values, defaults, Merge(values, defaults));
    }

    public static bool IsValid(AuthorizationPolicyUpdateDto values, bool global) =>
        (!global || values.ConsentDays.HasValue) && values.ConsentDays is not (< 1 or > 3650) &&
        (!global || values.AccessTokenMinutes.HasValue) && values.AccessTokenMinutes is not (< 1 or > 1440) &&
        (!global || values.RefreshTokenDays.HasValue) && values.RefreshTokenDays is not (< 1 or > 365) &&
        (!global || values.AuthorizationCodeMinutes.HasValue) && values.AuthorizationCodeMinutes is not (< 1 or > 10) &&
        (!global || values.SessionMinutes.HasValue) && values.SessionMinutes is not (< 1 or > 1440) &&
        (!global || values.RememberMeDays.HasValue) && values.RememberMeDays is not (< 1 or > 365) &&
        (!global || values.RequireConsent.HasValue) &&
        (!global || values.AllowPermanentConsent.HasValue);

    public async Task<AuthorizationPolicyItemDto?> SaveAsync(Guid? clientId, AuthorizationPolicyUpdateDto values)
    {
        var now = DateTimeOffset.UtcNow;
        int changed;
        if (clientId.HasValue)
        {
            var id = clientId.Value;
            ConsentType? consentType = values.RequireConsent switch
            {
                true => ConsentType.Explicit,
                false => ConsentType.Implicit,
                null => null
            };
            changed = await db.Clients.Where(x => x.Id == id).ExecuteUpdateAsync(update => update
                .Set(x => x.ConsentDays, values.ConsentDays)
                .Set(x => x.AccessTokenMinutes, values.AccessTokenMinutes)
                .Set(x => x.RefreshTokenDays, values.RefreshTokenDays)
                .Set(x => x.AuthorizationCodeMinutes, values.AuthorizationCodeMinutes)
                .Set(x => x.SessionMinutes, values.SessionMinutes)
                .Set(x => x.RememberMeDays, values.RememberMeDays)
                .Set(x => x.ConsentType, consentType)
                .Set(x => x.AllowPermanentConsent, values.AllowPermanentConsent)
                .Set(x => x.UpdatedTime, now));
        }
        else
        {
            var defaults = Merge(values, await DefaultsAsync());
            changed = await db.AuthorizationPolicyDefaults.Where(x => x.Id == DefaultsId).ExecuteUpdateAsync(update => update
                .Set(x => x.ConsentDays, defaults.ConsentDays)
                .Set(x => x.AccessTokenMinutes, defaults.AccessTokenMinutes)
                .Set(x => x.RefreshTokenDays, defaults.RefreshTokenDays)
                .Set(x => x.AuthorizationCodeMinutes, defaults.AuthorizationCodeMinutes)
                .Set(x => x.SessionMinutes, defaults.SessionMinutes)
                .Set(x => x.RememberMeDays, defaults.RememberMeDays)
                .Set(x => x.RequireConsent, defaults.RequireConsent)
                .Set(x => x.AllowPermanentConsent, defaults.AllowPermanentConsent)
                .Set(x => x.UpdatedTime, now));
            _defaults = null;
        }
        if (changed == 0)
        {
            return null;
        }
        await audit.AddAuditLogAsync("AuthorizationPolicy", "PolicyUpdated", clientId?.ToString() ?? "defaults");
        return await ReadAsync(clientId);
    }

    private async Task<AuthorizationPolicyDetailDto> DefaultsAsync()
    {
        if (_defaults is not null)
        {
            return _defaults;
        }
        var row = await db.AuthorizationPolicyDefaults.Where(x => x.Id == DefaultsId).FirstOrDefaultAsync()
            ?? throw new BusinessException(
                Localizer.AuthorizationPolicyDefaultsMissing,
                StatusCodes.Status500InternalServerError);
        return _defaults = new()
        {
            ConsentDays = row.ConsentDays,
            AccessTokenMinutes = row.AccessTokenMinutes,
            RefreshTokenDays = row.RefreshTokenDays,
            AuthorizationCodeMinutes = row.AuthorizationCodeMinutes,
            SessionMinutes = row.SessionMinutes,
            RememberMeDays = row.RememberMeDays,
            RequireConsent = row.RequireConsent,
            AllowPermanentConsent = row.AllowPermanentConsent,
        };
    }

    private static AuthorizationPolicyUpdateDto Overrides(Client client) => new()
    {
        ConsentDays = client.ConsentDays,
        AccessTokenMinutes = client.AccessTokenMinutes,
        RefreshTokenDays = client.RefreshTokenDays,
        AuthorizationCodeMinutes = client.AuthorizationCodeMinutes,
        SessionMinutes = client.SessionMinutes,
        RememberMeDays = client.RememberMeDays,
        RequireConsent = client.ConsentType.HasValue ? client.ConsentType != ConsentType.Implicit : null,
        AllowPermanentConsent = client.AllowPermanentConsent,
    };

    private static AuthorizationPolicyUpdateDto ToValues(AuthorizationPolicyDetailDto defaults) => new()
    {
        ConsentDays = defaults.ConsentDays,
        AccessTokenMinutes = defaults.AccessTokenMinutes,
        RefreshTokenDays = defaults.RefreshTokenDays,
        AuthorizationCodeMinutes = defaults.AuthorizationCodeMinutes,
        SessionMinutes = defaults.SessionMinutes,
        RememberMeDays = defaults.RememberMeDays,
        RequireConsent = defaults.RequireConsent,
        AllowPermanentConsent = defaults.AllowPermanentConsent,
    };

    private static AuthorizationPolicyDetailDto Merge(AuthorizationPolicyUpdateDto values, AuthorizationPolicyDetailDto defaults) => new()
    {
        ConsentDays = values.ConsentDays ?? defaults.ConsentDays,
        AccessTokenMinutes = values.AccessTokenMinutes ?? defaults.AccessTokenMinutes,
        RefreshTokenDays = values.RefreshTokenDays ?? defaults.RefreshTokenDays,
        AuthorizationCodeMinutes = values.AuthorizationCodeMinutes ?? defaults.AuthorizationCodeMinutes,
        SessionMinutes = values.SessionMinutes ?? defaults.SessionMinutes,
        RememberMeDays = values.RememberMeDays ?? defaults.RememberMeDays,
        RequireConsent = values.RequireConsent ?? defaults.RequireConsent,
        AllowPermanentConsent = values.AllowPermanentConsent ?? defaults.AllowPermanentConsent,
    };
}
