using Entity.IAMMod;
using System.Text.Json.Serialization;

namespace ApiService.Serialization;

[JsonSerializable(typeof(SigningKey))]
[JsonSerializable(typeof(List<SigningKey>))]
internal partial class IamCacheJsonContext : JsonSerializerContext;
