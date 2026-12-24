using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Share.Constants;

/// <summary>
/// OpenID Connect standard scopes
/// </summary>
public static class Scopes
{
    public const string Profile = "profile";
    public const string OpenId = OpenIdConnectScope.OpenId;
    public const string Email = OpenIdConnectScope.Email;
    public const string Address = OpenIdConnectScope.Address;
    public const string Phone = OpenIdConnectScope.Phone;
    public const string OfflineAccess = OpenIdConnectScope.OfflineAccess;
}
