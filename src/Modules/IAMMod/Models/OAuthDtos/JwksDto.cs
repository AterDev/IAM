using System.Text.Json.Serialization;

namespace IAMMod.Models.OAuthDtos;

/// <summary>
/// JSON Web Key Set
/// </summary>
/// <remarks>
/// Represents a set of JSON Web Keys as defined in RFC 7517.
/// Used to publish the public keys for JWT signature verification.
/// </remarks>
public class JwksDto
{
    /// <summary>
    /// Array of JSON Web Key values
    /// </summary>
    [JsonPropertyName("keys")]
    public required List<JsonWebKeyDto> Keys { get; set; }
}
