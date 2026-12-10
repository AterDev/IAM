using System.Text.Json.Serialization;

[JsonSerializable(typeof(BffSessionDto))]
internal sealed partial class BffJsonContext : JsonSerializerContext;
