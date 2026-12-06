using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace IAMMod.Models.OAuthDtos;

/// <summary>
/// OAuth/OIDC authorization request DTO
/// </summary>
public class AuthorizeRequestDto
{
    /// <summary>
    /// Response type. Currently only authorization code flow is supported.
    /// </summary>
    [FromQuery(Name = OpenIdConnectParameterNames.ResponseType)]
    [JsonPropertyName(OpenIdConnectParameterNames.ResponseType)]
    public required string ResponseType { get; set; }

    /// <summary>
    /// Client identifier
    /// </summary>
    [FromQuery(Name = OpenIdConnectParameterNames.ClientId)]
    [JsonPropertyName(OpenIdConnectParameterNames.ClientId)]
    public required string ClientId { get; set; }

    /// <summary>
    /// Redirect URI
    /// </summary>
    [FromQuery(Name = OpenIdConnectParameterNames.RedirectUri)]
    [JsonPropertyName(OpenIdConnectParameterNames.RedirectUri)]
    public required string RedirectUri { get; set; }

    /// <summary>
    /// Requested scopes (space-separated)
    /// </summary>
    [FromQuery(Name = OpenIdConnectParameterNames.Scope)]
    [JsonPropertyName(OpenIdConnectParameterNames.Scope)]
    public string? Scope { get; set; }

    /// <summary>
    /// State parameter for CSRF protection
    /// </summary>
    [FromQuery(Name = OpenIdConnectParameterNames.State)]
    [JsonPropertyName(OpenIdConnectParameterNames.State)]
    public string? State { get; set; }

    /// <summary>
    /// PKCE code challenge
    /// </summary>
    [FromQuery(Name = "code_challenge")]
    [JsonPropertyName("code_challenge")]
    public string? CodeChallenge { get; set; }

    /// <summary>
    /// PKCE code challenge method (plain, S256)
    /// </summary>
    [FromQuery(Name = "code_challenge_method")]
    [JsonPropertyName("code_challenge_method")]
    public string? CodeChallengeMethod { get; set; }

    /// <summary>
    /// Response mode. Currently only query mode is supported.
    /// </summary>
    [FromQuery(Name = "response_mode")]
    [JsonPropertyName("response_mode")]
    public string? ResponseMode { get; set; }

    /// <summary>
    /// Nonce for OIDC
    /// </summary>
    [FromQuery(Name = OpenIdConnectParameterNames.Nonce)]
    [JsonPropertyName(OpenIdConnectParameterNames.Nonce)]
    public string? Nonce { get; set; }

    /// <summary>
    /// Prompt parameter (none, login, consent, select_account)
    /// </summary>
    [FromQuery(Name = OpenIdConnectParameterNames.Prompt)]
    [JsonPropertyName(OpenIdConnectParameterNames.Prompt)]
    public string? Prompt { get; set; }
}
