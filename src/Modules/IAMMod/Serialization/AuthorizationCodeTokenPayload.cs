using System.Text.Json.Serialization;

namespace IAMMod.Serialization;

/// <summary>Payload persisted with an authorization-code token.</summary>
public sealed record AuthorizationCodeTokenPayload(
    [property: JsonPropertyName("authorization_id")] Guid AuthorizationId);
