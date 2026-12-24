using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Share.Constants;

/// <summary>
/// OAuth 2.0 grant type values
/// </summary>
public static class GrantTypes
{
    public const string AuthorizationCode = OpenIdConnectGrantTypes.AuthorizationCode;
    public const string RefreshToken = OpenIdConnectGrantTypes.RefreshToken;
    public const string ClientCredentials = OpenIdConnectGrantTypes.ClientCredentials;
    public const string Password = OpenIdConnectGrantTypes.Password;
    public const string DeviceCode = "urn:ietf:params:oauth:grant-type:device_code";
}
