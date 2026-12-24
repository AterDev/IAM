using System.Net;

namespace ApiService.Browser;

internal sealed record ConsentForm(
    string ClientId,
    string Scope,
    string? State,
    string? Nonce,
    string? CodeChallenge,
    string? CodeChallengeMethod,
    string? RedirectUri,
    string? ResponseType,
    bool RememberConsent)
{
    internal string HiddenFields() => string.Concat(
        Hidden("client_id", ClientId),
        Hidden("scope", Scope),
        Hidden("state", State),
        Hidden("nonce", Nonce),
        Hidden("code_challenge", CodeChallenge),
        Hidden("code_challenge_method", CodeChallengeMethod),
        Hidden("redirect_uri", RedirectUri),
        Hidden("response_type", ResponseType));

    private static string Hidden(string name, string? value) => $"<input type=\"hidden\" name=\"{WebUtility.HtmlEncode(name)}\" value=\"{WebUtility.HtmlEncode(value ?? string.Empty)}\">";
}
