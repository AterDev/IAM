using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace ApiService;

internal static class AuthenticationIssuer
{
    public static void Configure(WebApplication app)
    {
        const string key = "Authentication:Issuer";
        var configured = app.Configuration[key]?.Trim();
        if (!string.IsNullOrEmpty(configured))
        {
            if (!Uri.TryCreate(configured, UriKind.Absolute, out var uri)
                || uri.Scheme is not ("http" or "https") || uri.UserInfo.Length != 0
                || uri.Query.Length != 0 || uri.Fragment.Length != 0)
            {
                throw new InvalidOperationException("Authentication:Issuer 必须是有效的 HTTP 或 HTTPS 地址。");
            }

            app.Configuration[key] = uri.AbsoluteUri.TrimEnd('/');
            return;
        }

        // Kestrel 绑定后才能得到实际端口，包括系统分配的动态端口。
        app.Lifetime.ApplicationStarted.Register(() =>
        {
            var address = app.Urls.Select(BindingAddress.Parse)
                .OrderByDescending(item => item.Scheme == "https")
                .First();
            var host = address.Host.Trim('[', ']');
            if (host is "*" or "+" or "0.0.0.0" or "::")
            {
                host = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(item => item.OperationalStatus == OperationalStatus.Up
                        && item.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .Select(item => item.GetIPProperties())
                    .OrderByDescending(item => item.GatewayAddresses.Count != 0)
                    .SelectMany(item => item.UnicastAddresses)
                    .Select(item => item.Address)
                    .FirstOrDefault(ip => ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                    ?.ToString() ?? IPAddress.Loopback.ToString();
            }

            var issuer = new UriBuilder(address.Scheme, host, address.Port).Uri.GetLeftPart(UriPartial.Authority);
            app.Configuration[key] = issuer;
            app.Logger.LogInformation("Using local authentication issuer {Issuer}", issuer);
        });
    }
}
