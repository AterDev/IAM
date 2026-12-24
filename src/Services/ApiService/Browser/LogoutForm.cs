using System.Net;

namespace ApiService.Browser;

internal sealed record LogoutForm(string? PostLogoutRedirectUri, string? State, string? IdTokenHint)
{
    internal string HiddenFields() => string.Concat(
        Hidden("post_logout_redirect_uri", PostLogoutRedirectUri),
        Hidden("state", State),
        Hidden("id_token_hint", IdTokenHint));

    private static string Hidden(string name, string? value) => $"<input type=\"hidden\" name=\"{WebUtility.HtmlEncode(name)}\" value=\"{WebUtility.HtmlEncode(value ?? string.Empty)}\">";
}
