using Microsoft.Extensions.Configuration;

namespace IAMMod.Services;

/// <summary>相对路径只用于内置管理台的登记值，协议请求始终使用完整地址。</summary>
internal static class AdminWebClientDefaults
{
    public const string ClientId = PermissionSeedCatalog.AdminWebClientCode;
    public const string RedirectUri = "/auth/callback";
    public const string PostLogoutRedirectUri = "/";

    public static bool IsWebUri(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.Scheme is "http" or "https"
        && uri.UserInfo.Length == 0 && uri.Fragment.Length == 0
        && uri.IsWellFormedOriginalString();

    public static bool MatchesOrigin(IConfiguration configuration, string? value, string path)
    {
        // Aspire 将管理台开发代理与示例应用共用的签发地址分开配置。
        var originAddress = configuration["Authentication:AdminOrigin"] ?? configuration["Authentication:Issuer"];
        if (!Uri.TryCreate(originAddress, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
        {
            return false;
        }

        var origin = uri.GetLeftPart(UriPartial.Authority);
        return value == origin + path || (path == PostLogoutRedirectUri && value == origin);
    }
}
