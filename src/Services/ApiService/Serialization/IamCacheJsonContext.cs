using Entity.IAMMod;
using IAMMod.Services;
using System.Text.Json.Serialization;

namespace ApiService.Serialization;

[JsonSerializable(typeof(SigningKey))]
[JsonSerializable(typeof(List<SigningKey>))]
[JsonSerializable(typeof(SessionValidationCacheEntry))]
internal partial class IamCacheJsonContext : JsonSerializerContext;
