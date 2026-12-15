using Entity.IAMMod;
using IAMMod.Services;
using Microsoft.Extensions.Caching.Hybrid;
using ServiceDefaults;

namespace ApiService.Serialization;

internal static class ApiCacheRegistration
{
    public static void AddIamCacheSerializers(this IServiceCollection services)
    {
        var json = IamCacheJsonContext.Default;
        services.AddSingleton<IHybridCacheSerializer<SigningKey>>(new JsonCacheSerializer<SigningKey>(json.SigningKey));
        services.AddSingleton<IHybridCacheSerializer<List<SigningKey>>>(new JsonCacheSerializer<List<SigningKey>>(json.ListSigningKey));
        services.AddSingleton<IHybridCacheSerializer<SessionValidationCacheEntry>>(new JsonCacheSerializer<SessionValidationCacheEntry>(json.SessionValidationCacheEntry));
    }
}
