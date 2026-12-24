using Microsoft.Extensions.Configuration;

namespace AppHost;

public static class AppSettingsHelper
{
    /// <summary>
    /// Loads Aspire configuration from appsettings and parses required values.
    /// </summary>
    /// <param name="environment">The environment name, e.g. "Development".</param>
    /// <returns>AspireSetting instance with parsed values.</returns>
    public static AspireSetting LoadAspireSettings(IConfiguration config)
    {
        var components = config.GetSection("Components");
        var cacheType = components["Cache"] ?? "Memory";

        return new AspireSetting
        {
            CacheType = cacheType,
            EnableNats = components.GetValue<bool>("EnableNats"),
            EnableQdrant = components.GetValue<bool>("EnableQdrant"),
        };
    }
}
