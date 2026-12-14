using System.Text.Json.Serialization;

namespace IAMMod.Models.OAuthDtos;

/// <summary>
/// The current IAM login-session state for the authenticated subject.
/// </summary>
public sealed class SessionStatusDto
{
    [JsonPropertyName("active")]
    public bool Active { get; init; }

    [JsonPropertyName("sub")]
    public required string SubjectId { get; init; }

    [JsonPropertyName("sid")]
    public required string SessionId { get; init; }
}
