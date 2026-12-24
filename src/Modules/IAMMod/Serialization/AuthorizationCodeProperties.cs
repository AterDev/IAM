using System.Text.Json.Serialization;

namespace IAMMod.Serialization;

/// <summary>Properties persisted with an authorization-code grant.</summary>
public sealed record AuthorizationCodeProperties(
    [property: JsonPropertyName("redirect_uri")] string RedirectUri,
    [property: JsonPropertyName("code_challenge")] string? CodeChallenge,
    [property: JsonPropertyName("code_challenge_method")] string? CodeChallengeMethod,
    [property: JsonPropertyName("nonce")] string? Nonce,
    [property: JsonPropertyName("sid")] string? SessionId);
