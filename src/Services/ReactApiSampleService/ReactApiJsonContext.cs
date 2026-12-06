using System.Text.Json.Serialization;

namespace ReactApiSampleService;

[JsonSerializable(typeof(ReactPublicMessageDto))]
[JsonSerializable(typeof(ReactProtectedMessageDto))]
internal partial class ReactApiJsonContext : JsonSerializerContext;
