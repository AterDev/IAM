using System.Text.Json.Serialization;

namespace IAMMod.Models.OAuthDtos;

/// <summary>Claims released to an authenticated UserInfo client.</summary>
public sealed class UserInfoDto
{
    public required string Sub { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name { get; init; }

    [JsonPropertyName("preferred_username")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PreferredUsername { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? UserName { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? AdUserName { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DisplayName { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Position { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Email { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<UserAffiliationDto>? Roles { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<UserAffiliationDto>? Organizations { get; init; }

    public static UserInfoDto FromEntity(User user, bool profile, bool email,
        List<UserAffiliationDto>? roles = null, List<UserAffiliationDto>? organizations = null) => new()
    {
        Roles = profile ? roles ?? [] : null,
        Organizations = profile ? organizations ?? [] : null,
        Sub = user.Id.ToString(),
        Name = profile ? user.UserName : null,
        PreferredUsername = profile ? user.UserName : null,
        UserName = profile ? user.UserName : null,
        AdUserName = profile ? user.AdUserName : null,
        DisplayName = profile ? user.DisplayName : null,
        Position = profile ? user.Position : null,
        Description = profile ? user.Description : null,
        Email = email ? user.Email : null,
    };
}
