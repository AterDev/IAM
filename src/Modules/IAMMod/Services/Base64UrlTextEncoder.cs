namespace IAMMod.Services;

/// <summary>
/// 简单的 Base64Url 编码器，避免依赖特定的库
/// </summary>
internal static class Base64UrlTextEncoder
{
    public static string Encode(byte[] data)
    {
        return Convert.ToBase64String(data)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}
