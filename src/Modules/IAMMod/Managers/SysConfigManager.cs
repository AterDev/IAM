using System.Text.Json;
using IAMMod.Models.SysConfigDtos;
using IAMMod.Serialization;

namespace IAMMod.Managers;

/// <summary>Stores site-wide configuration using a typed contract for each supported category.</summary>
public sealed class SysConfigManager(DefaultDbContext db, AuditLogManager audit, ILogger<SysConfigManager> logger)
{
    public const string Website = "website";
    private static readonly WebsiteSettingsDto Defaults = new("", "");

    public async Task<WebsiteSettingsDto> GetWebsiteAsync(CancellationToken cancellationToken)
    {
        var row = await db.SysConfigs.Where(x => x.Category == Website).FirstOrDefaultAsync(cancellationToken);
        if (row is null || row.Value == "{}")
        {
            return Defaults;
        }

        try
        {
            var settings = JsonSerializer.Deserialize(row.Value, IamModJsonSerializerContext.Default.WebsiteSettingsDto);
            if (settings is not null && IsValid(settings))
            {
                return settings;
            }
        }
        catch (JsonException)
        {
            // Invalid branding must not prevent users from signing in to correct it.
        }
        logger.LogWarning("Invalid website settings. Using default branding.");
        return Defaults;
    }

    public static bool IsValid(WebsiteSettingsDto settings)
    {
        if (settings.EnterpriseName is not { Length: <= 100 } name || name.Any(char.IsControl)
            || settings.LogoUrl is not { Length: <= 2048 } url || url.Any(char.IsControl))
        {
            return false;
        }

        url = url.Trim();
        if (url.Length == 0) return true;
        if (url.Contains('\\')) return false;
        if (url.StartsWith('/')) return !url.StartsWith("//", StringComparison.Ordinal);
        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0
            && uri.IsWellFormedOriginalString();
    }

    public async Task<WebsiteSettingsDto?> SaveWebsiteAsync(WebsiteSettingsDto settings, CancellationToken cancellationToken)
    {
        var normalized = new WebsiteSettingsDto(settings.EnterpriseName.Trim(), settings.LogoUrl.Trim());
        var json = JsonSerializer.Serialize(normalized, IamModJsonSerializerContext.Default.WebsiteSettingsDto);
        var now = DateTimeOffset.UtcNow;
        var changed = await db.SysConfigs.Where(x => x.Category == Website)
            .ExecuteUpdateAsync(update => update.Set(x => x.Value, json).Set(x => x.UpdatedTime, now),
                cancellationToken: cancellationToken);
        if (changed == 0) return null;
        await audit.AddAuditLogAsync("SysConfig", "WebsiteSettingsUpdated", Website);
        return normalized;
    }
}
