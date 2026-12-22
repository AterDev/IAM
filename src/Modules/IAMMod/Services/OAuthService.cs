using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.Tokens;
using Perigon.AspNetCore.Options;
using Share.Constants;
using Share.Exceptions;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace IAMMod.Services;

/// <summary>
/// OAuth/OIDC 核心业务逻辑服务
/// </summary>
public class OAuthService(
    ILogger<OAuthService> logger,
    IOptions<JwtOption> options,
    IConfiguration configuration)
{
    private readonly ILogger<OAuthService> _logger = logger;
    private readonly string Audience = options.Value.ValidAudiences;
    private readonly string Issuer = configuration["Authentication:Issuer"]
        ?? configuration[$"{JwtOption.ConfigPath}:ValidIssuer"]
        ?? throw new InvalidOperationException("未找到有效的Issuer配置");

    /// <summary>
    /// 生成 JWT Token
    /// </summary>
    public string GenerateToken(
        IEnumerable<Claim> claims,
        SigningKey signingKey,
        int expiresInSeconds = 3600,
        string? issuer = null,
        bool includeDefaultAudience = true,
        string? type = null,
        string[]? roles = null
    )
    {
        issuer ??= Issuer;
        ArgumentNullException.ThrowIfNull(claims);
        ArgumentNullException.ThrowIfNull(signingKey);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(expiresInSeconds);

        using RSA rsa = RSAHelper.ImportPrivateKey(signingKey.PrivateKey);
        try
        {
            var issuedAt = DateTimeOffset.UtcNow;
            var rsaKey = new RsaSecurityKey(rsa) { KeyId = signingKey.KeyId };
            var signingCredentials = new SigningCredentials(rsaKey, SecurityAlgorithms.RsaSha256)
            {
                CryptoProviderFactory = new CryptoProviderFactory
                {
                    CacheSignatureProviders = false
                }
            };

            if (includeDefaultAudience && !string.IsNullOrWhiteSpace(Audience))
            {
                claims = claims.Append(new Claim(JwtRegisteredClaimNames.Aud, Audience));
            }

            if (!claims.Any(claim => claim.Type == JwtRegisteredClaimNames.Iat))
            {
                claims = claims.Append(
                    new Claim(
                        JwtRegisteredClaimNames.Iat,
                        issuedAt.ToUnixTimeSeconds().ToString(),
                        ClaimValueTypes.Integer64
                    )
                );
            }

            var jwt = new JwtSecurityToken(
                issuer: issuer,
                claims: claims,
                notBefore: issuedAt.UtcDateTime,
                expires: issuedAt.UtcDateTime.AddSeconds(expiresInSeconds),
                signingCredentials: signingCredentials
            );
            if (roles is not null)
            {
                jwt.Payload["roles"] = roles;
            }

            if (!string.IsNullOrWhiteSpace(type))
            {
                jwt.Header["typ"] = type;
            }

            var handler = new JwtSecurityTokenHandler();
            var token = handler.WriteToken(jwt);
            return token;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating JWT token");
            throw new BusinessException("TokenGenerationFailed", StatusCodes.Status500InternalServerError);
        }
        finally
        {
            rsa.Dispose();
        }
    }

    /// <summary>
    /// 验证 PKCE
    /// </summary>
    public static bool ValidatePkce(string verifier, string challenge, string method)
    {
        if (method.Equals("plain", StringComparison.OrdinalIgnoreCase))
        {
            return verifier == challenge;
        }

        if (method.Equals("S256", StringComparison.OrdinalIgnoreCase))
        {
            var sha256 = SHA256.HashData(Encoding.UTF8.GetBytes(verifier));
            var computed = Base64UrlTextEncoder.Encode(sha256);
            return computed == challenge;
        }

        return false;
    }

    /// <summary>
    /// 生成授权码
    /// </summary>
    public static string GenerateAuthorizationCode()
    {
        return GenerateRandomString(32);
    }

    /// <summary>
    /// 生成 Token 引用/随机标识符
    /// </summary>
    public static string GenerateTokenReference()
    {
        return GenerateRandomString(32);
    }

    private static string GenerateRandomString(int bytes)
    {
        var buffer = new byte[bytes];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(buffer);
        return Base64UrlTextEncoder.Encode(buffer);
    }
}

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
