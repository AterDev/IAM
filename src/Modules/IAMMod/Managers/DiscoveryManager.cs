using System.Security.Cryptography;
using Entity.IAMMod;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace IAMMod.Managers;

/// <summary>
/// Manager for OIDC Discovery and JWKS endpoints
/// </summary>
public class DiscoveryManager(
    DefaultDbContext context,
    ILogger<DiscoveryManager> logger,
    IConfiguration configuration
) : ManagerBase<DefaultDbContext>(context, logger)
{
    private readonly IConfiguration _configuration = configuration;

    /// <summary>
    /// Get OpenID Connect configuration document
    /// </summary>
    /// <param name="issuer">The issuer URL (must be validated by caller)</param>
    /// <returns>OIDC configuration document</returns>
    public async Task<OidcConfigurationDto> GetConfigurationAsync(string issuer)
    {
        var baseUrl = issuer.TrimEnd('/');
        var scopes = await _dbContext.ApiScopes
            .Where(s => !s.IsDeleted)
            .OrderBy(s => s.Name)
            .Select(s => s.Name)
            .ToScalarListAsync();

        return new OidcConfigurationDto
        {
            Issuer = baseUrl,
            AuthorizationEndpoint = $"{baseUrl}/connect/authorize",
            TokenEndpoint = $"{baseUrl}/connect/token",
            UserinfoEndpoint = $"{baseUrl}/connect/userinfo",
            JwksUri = $"{baseUrl}/.well-known/jwks",
            RevocationEndpoint = $"{baseUrl}/connect/revoke",
            IntrospectionEndpoint = $"{baseUrl}/connect/introspect",
            DeviceAuthorizationEndpoint = $"{baseUrl}/connect/device",
            EndSessionEndpoint = $"{baseUrl}/connect/logout",
            ResponseTypesSupported = ["code"],
            GrantTypesSupported =
            [
                "authorization_code",
                "client_credentials",
                "refresh_token",
                "password",
                "urn:ietf:params:oauth:grant-type:device_code",
            ],
            SubjectTypesSupported = ["public"],
            IdTokenSigningAlgValuesSupported = ["RS256"],
            ScopesSupported = scopes,
            TokenEndpointAuthMethodsSupported = ["client_secret_basic", "client_secret_post"],
            ClaimsSupported =
            [
                "sub",
                "name",
                "preferred_username",
                "userName",
                "adUserName",
                "displayName",
                "position",
                CustomClaimTypes.Roles,
                "organizations",
                "description",
                "email",
            ],
            CodeChallengeMethodsSupported = ["S256"],
            RequestParameterSupported = false,
            RequestUriParameterSupported = false,
            RequireRequestUriRegistration = false,
        };
    }

    /// <summary>
    /// Get JSON Web Key Set (JWKS) containing public keys for token verification
    /// 注意：密钥由调用者提供，符合 Controller 协调 Manager 的规则。
    /// </summary>
    /// <returns>JWKS document with public keys</returns>
    public Task<JwksDto> GetJwksAsync(IEnumerable<SigningKey> signingKeys)
    {
        var keys = new List<JsonWebKeyDto>();

        foreach (var key in signingKeys)
        {
            try
            {
                var jwk = ConvertToJsonWebKey(key);
                if (jwk != null)
                {
                    keys.Add(jwk);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to convert signing key {KeyId} to JWK", key.KeyId);
            }
        }

        return Task.FromResult(new JwksDto { Keys = keys });
    }

    /// <summary>
    /// Convert SigningKey entity to JsonWebKeyDto
    /// </summary>
    private static JsonWebKeyDto? ConvertToJsonWebKey(SigningKey key)
    {
        if (string.IsNullOrEmpty(key.PublicKey))
        {
            return null;
        }

        try
        {
            // Current keys are stored as PKCS#1 RSA public keys. Keep the
            // SubjectPublicKeyInfo fallback for keys created by older builds.
            using var rsa = RSA.Create();
            var publicKeyBytes = Convert.FromBase64String(key.PublicKey);

            try
            {
                rsa.ImportRSAPublicKey(publicKeyBytes, out _);
            }
            catch (CryptographicException)
            {
                rsa.ImportSubjectPublicKeyInfo(publicKeyBytes, out _);
            }

            // Validate the actual RSA modulus size, rather than encoded byte length.
            if (rsa.KeySize < 2048)
            {
                return null;
            }

            var parameters = rsa.ExportParameters(false);

            // Validate that required parameters are present
            return parameters.Modulus == null || parameters.Exponent == null
                ? null
                : new JsonWebKeyDto
                {
                    Kty = "RSA",
                    Use = "sig",
                    Kid = key.KeyId,
                    Alg = key.Algorithm ?? "RS256",
                    N = Base64UrlEncoder.Encode(parameters.Modulus),
                    E = Base64UrlEncoder.Encode(parameters.Exponent),
                };
        }
        catch (CryptographicException)
        {
            // Invalid key format
            return null;
        }
        catch (FormatException)
        {
            // Invalid base64 string
            return null;
        }
    }

    /// <summary>
    /// Get user information based on access token claims
    /// </summary>
    /// <param name="userId">User ID from token subject claim</param>
    /// <param name="scopes">Requested scopes</param>
    /// <returns>User information DTO</returns>
    public async Task<UserInfoDto?> GetUserInfoAsync(Guid userId, List<string> scopes)
    {
        var user = await _dbContext
            .Users.Where(u => u.Id == userId && !u.IsDeleted)
            .FirstOrDefaultAsync();

        if (user is null || !scopes.Contains("profile"))
        {
            return user is null ? null : UserInfoDto.FromEntity(user, false, scopes.Contains("email"));
        }

        var roleIds = await _dbContext.UserRoles.Where(item => item.UserId == userId)
            .Select(item => item.RoleId).ToScalarListAsync();
        List<Role> roles = roleIds.Count == 0 ? [] : await _dbContext.Roles
            .Where(item => !item.IsDeleted && Enumerable.Contains(roleIds, item.Id)).ToListAsync();
        var organizationIds = await _dbContext.OrganizationUsers.Where(item => item.UserId == userId)
            .Select(item => item.OrganizationId).ToScalarListAsync();
        List<Organization> organizations = organizationIds.Count == 0 ? [] : await _dbContext.Organizations
            .Where(item => !item.IsDeleted && Enumerable.Contains(organizationIds, item.Id)).ToListAsync();

        return UserInfoDto.FromEntity(user, true, scopes.Contains("email"),
            roles.OrderBy(role => role.Name)
                .Select(role => new UserAffiliationDto(role.Id, role.Name, role.NormalizedName)).ToList(),
            organizations.OrderBy(org => org.Path)
                .Select(org => new UserAffiliationDto(org.Id, org.Name, org.Path ?? $"/{org.Id}/")).ToList());
    }
}
