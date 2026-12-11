using EntityFramework.AppDbContext;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Perigon.PostgreSQL.RawSql;

namespace IAMMod;

/// <summary>
/// IAM 模块数据初始化，在数据库结构就绪后由宿主调用。
/// </summary>
public static class InitModule
{
    public static Task InitializeAsync(
        DefaultDbContext context,
        IConfiguration configuration,
        IHostEnvironment hostEnvironment,
        ILogger logger,
        CancellationToken cancellationToken = default) =>
        context.TransactionAsync(
            ct => SeedInTransactionAsync(context, configuration, hostEnvironment, logger, ct),
            cancellationToken);

    private static async Task SeedInTransactionAsync(
        DefaultDbContext context,
        IConfiguration configuration,
        IHostEnvironment hostEnvironment,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        // 串行化首次初始化；任一环节失败时签名密钥一并回滚。
        await context.SqlCommand($"SELECT pg_advisory_xact_lock(hashtextextended({"iam-seed-v1"}, 0))")
            .ExecuteAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var hasActiveKey = await context.SigningKeys
            .Where(k => k.IsActive && k.ActivationDate <= now && (k.ExpirationDate == null || k.ExpirationDate > now))
            .AnyAsync(cancellationToken);
        if (hasActiveKey)
        {
            await RepairLegacyMenuPermissionsAsync(context, cancellationToken);
            if (hostEnvironment.IsDevelopment())
            {
                await SeedReactSampleClientAsync(context, cancellationToken);
                await SeedFastApiBffClientAsync(context, configuration, cancellationToken);
            }
            return;
        }

        logger.LogInformation("No active signing key found, generating initial key...");
        var (publicKey, privateKey) = RSAHelper.GenerateKeys();
        var signingKey = new SigningKey
        {
            KeyId = Guid.CreateVersion7().ToString(),
            Algorithm = "RS256",
            KeyType = "RSA",
            PrivateKey = privateKey,
            PublicKey = publicKey,
            Usage = "signing",
            ActivationDate = now,
            ExpirationDate = now.AddDays(365),
            IsActive = true,
            IsDeleted = false
        };

        await context.SigningKeys.InsertAsync(signingKey, returning: false, cancellationToken: cancellationToken);
        logger.LogInformation("Initial signing key generated: {KeyId}", signingKey.KeyId);
        await SeedOAuthDataAsync(context, configuration, hostEnvironment, cancellationToken);
        if (hostEnvironment.IsDevelopment())
        {
            await SeedReactSampleClientAsync(context, cancellationToken);
            await SeedFastApiBffClientAsync(context, configuration, cancellationToken);
        }
        await SeedInitialDataAsync(context, logger, cancellationToken);
        await SeedPermissionDataAsync(context, cancellationToken);
    }

    private static async Task RepairLegacyMenuPermissionsAsync(DefaultDbContext context, CancellationToken cancellationToken)
    {
        var adminClient = await context.Clients
            .FirstOrDefaultAsync(item => item.ClientIdentifier == PermissionSeedCatalog.AdminWebClientCode, cancellationToken);
        if (adminClient is null)
        {
            return;
        }

        foreach (var root in PermissionSeedCatalog.AdminWebMenuPermissions)
        {
            await RepairLegacyMenuPermissionAsync(context, root, adminClient.Id, cancellationToken);
        }
    }

    private static async Task RepairLegacyMenuPermissionAsync(
        DefaultDbContext context, PermissionSeedDefinition seed, Guid adminClientId, CancellationToken cancellationToken)
    {
        await context.Permissions
            .Where(item => item.Code == seed.Code && (int)item.Type == 0 && item.OwnedClientId == null)
            .ExecuteUpdateAsync(update => update
                .Set(item => item.Type, PermissionType.Menu)
                .Set(item => item.OwnedClientId, adminClientId), cancellationToken: cancellationToken);

        foreach (var child in seed.Children)
        {
            await RepairLegacyMenuPermissionAsync(context, child, adminClientId, cancellationToken);
        }
    }

    private static async Task SeedReactSampleClientAsync(DefaultDbContext context, CancellationToken cancellationToken)
    {
        const string clientId = "ReactSampleClient";
        if (await context.Clients.AnyAsync(c => c.ClientIdentifier == clientId, cancellationToken))
        {
            return;
        }

        var apiScope = await context.ApiScopes.FirstOrDefaultAsync(s => s.Name == "ReactSampleAPI", cancellationToken);
        if (apiScope is null)
        {
            apiScope = new ApiScope { Name = "ReactSampleAPI", DisplayName = "ReactSampleAPI", Description = "React 示例 API" };
            await context.ApiScopes.InsertAsync(apiScope, returning: false, cancellationToken: cancellationToken);
        }
        var resource = await context.ApiResources.FirstOrDefaultAsync(r => r.Name == "ReactSampleAPI", cancellationToken);
        if (resource is null)
        {
            resource = new ApiResource { Name = "ReactSampleAPI", DisplayName = "ReactSampleAPI", Description = "React 示例 API" };
            await context.ApiResources.InsertAsync(resource, returning: false, cancellationToken: cancellationToken);
        }
        var scopes = await context.ApiScopes
            .Where(s => s.Name == "openid" || s.Name == "profile" || s.Name == "email" || s.Name == "ReactSampleAPI")
            .ToListAsync(cancellationToken);
        if (scopes.Count != 4)
        {
            throw new InvalidOperationException("The React sample requires the default OIDC scopes and ReactSampleAPI scope.");
        }

        var client = new Client
        {
            ClientId = clientId,
            DisplayName = "React SSO 示例",
            Description = "本地开发环境的 OIDC 授权码与 PKCE 示例",
            Type = ClientType.Public,
            ApplicationType = ApplicationType.Spa,
            RequirePkce = true,
            ConsentType = ConsentType.Implicit,
            RedirectUris = ["http://127.0.0.1:4202/auth/callback"],
            PostLogoutRedirectUris = ["http://127.0.0.1:4202"],
        };
        await context.Clients.InsertAsync(client, returning: false, cancellationToken: cancellationToken);
        await context.ClientScopes.BulkInsertAsync(
            scopes.Select(scope => new ClientScope { ClientId = client.Id, ScopeId = scope.Id }),
            cancellationToken: cancellationToken);
        await context.ClientResources.InsertAsync(
            new ClientResource { ClientId = client.Id, ApiResourceId = resource.Id },
            returning: false, cancellationToken: cancellationToken);
    }

    private static async Task SeedFastApiBffClientAsync(
        DefaultDbContext context,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        const string clientId = "FastApiBffSampleClient";
        var clientSecret = configuration["FastApi:ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientSecret))
        {
            return;
        }

        if (await context.Clients.AnyAsync(c => c.ClientIdentifier == clientId, cancellationToken))
        {
            return;
        }

        var apiScope = await context.ApiScopes.FirstOrDefaultAsync(s => s.Name == "ReactSampleAPI", cancellationToken);
        var resource = await context.ApiResources.FirstOrDefaultAsync(r => r.Name == "ReactSampleAPI", cancellationToken);
        if (apiScope is null || resource is null)
        {
            throw new InvalidOperationException("The FastAPI sample requires the ReactSampleAPI scope and resource.");
        }

        var scopes = await context.ApiScopes
            .Where(s => s.Name == "openid" || s.Name == "profile" || s.Name == "email" || s.Name == "ReactSampleAPI")
            .ToListAsync(cancellationToken);
        if (scopes.Count != 4)
        {
            throw new InvalidOperationException("The FastAPI sample requires the default OIDC scopes and ReactSampleAPI scope.");
        }

        var redirectUris = new[]
        {
            "https://localhost:4301/auth/callback",
            "http://localhost:4301/auth/callback",
        };
        var postLogoutRedirectUris = new[]
        {
            "https://localhost:4301/",
            "http://localhost:4301/",
        };
        var salt = HashCrypto.BuildSalt();
        var client = new Client
        {
            ClientId = clientId,
            SecretSalt = salt,
            SecretHash = HashCrypto.GeneratePwd(clientSecret, salt),
            DisplayName = "FastAPI BFF 示例客户端",
            Description = "FastAPI + Jinja2 服务端 BFF 的 OIDC 授权码与 PKCE 客户端",
            Type = ClientType.Confidential,
            ApplicationType = ApplicationType.Web,
            RequirePkce = true,
            ConsentType = ConsentType.Explicit,
            RedirectUris = [.. redirectUris],
            PostLogoutRedirectUris = [.. postLogoutRedirectUris],
            RegistrationStatus = ClientRegistrationStatus.Approved,
        };
        await context.Clients.InsertAsync(client, returning: false, cancellationToken: cancellationToken);

        var existingScopeIds = await context.ClientScopes
            .Where(cs => cs.ClientId == client.Id)
            .Select(cs => cs.ScopeId)
            .ToScalarListAsync(cancellationToken);
        var missingScopes = scopes
            .Where(scope => !existingScopeIds.Contains(scope.Id))
            .Select(scope => new ClientScope { ClientId = client.Id, ScopeId = scope.Id })
            .ToList();
        if (missingScopes.Count > 0)
        {
            await context.ClientScopes.BulkInsertAsync(missingScopes, cancellationToken: cancellationToken);
        }

        if (!await context.ClientResources.AnyAsync(cr => cr.ClientId == client.Id && cr.ApiResourceId == resource.Id, cancellationToken))
        {
            await context.ClientResources.InsertAsync(new ClientResource
            {
                ClientId = client.Id,
                ApiResourceId = resource.Id,
            }, returning: false, cancellationToken: cancellationToken);
        }
    }

    private static async Task SeedInitialDataAsync(
        DefaultDbContext context,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var superAdminRole = await EnsureRoleAsync(
            context,
            WebConst.SuperAdmin,
            "System Administrator Role",
            cancellationToken);

        await EnsureRoleAsync(
            context,
            WebConst.AdminUser,
            "System Administrator User Role",
            cancellationToken);

        var adminUserName = "admin";
        var normalizedAdminUserName = adminUserName.ToUpperInvariant();
        var adminEmail = "admin@default.com";
        var normalizedAdminEmail = adminEmail.ToUpperInvariant();
        var adminUser = await FindAdminUserAsync(
            context,
            adminUserName,
            normalizedAdminUserName,
            adminEmail,
            normalizedAdminEmail,
            logger,
            cancellationToken);

        if (adminUser == null)
        {
            var salt = HashCrypto.BuildSalt();
            adminUser = new User
            {
                UserName = adminUserName,
                NormalizedUserName = normalizedAdminUserName,
                Email = adminEmail,
                NormalizedEmail = normalizedAdminEmail,
                EmailConfirmed = true,
                PasswordSalt = salt,
                PasswordHash = HashCrypto.GeneratePwd("Perigon.2026", salt),
                SecurityStamp = Guid.NewGuid().ToString(),
                ConcurrencyStamp = Guid.NewGuid().ToString(),
                LockoutEnabled = true,
                PhoneNumberConfirmed = false,
                IsTwoFactorEnabled = false,
                AccessFailedCount = 0,
            };

            await context.Users.InsertAsync(adminUser, returning: false, cancellationToken: cancellationToken);
        }
        else
        {
            var requiresUpdate = false;

            if (!string.Equals(adminUser.Email, adminEmail, StringComparison.OrdinalIgnoreCase))
            {
                adminUser.Email = adminEmail;
                requiresUpdate = true;
            }

            if (!string.Equals(adminUser.NormalizedEmail, normalizedAdminEmail, StringComparison.Ordinal))
            {
                adminUser.NormalizedEmail = normalizedAdminEmail;
                requiresUpdate = true;
            }

            if (!adminUser.EmailConfirmed)
            {
                adminUser.EmailConfirmed = true;
                requiresUpdate = true;
            }

            if (requiresUpdate)
            {
                adminUser.UpdatedTime = DateTimeOffset.UtcNow;
                await context.Users
                    .Where(item => item.Id == adminUser.Id)
                    .ExecuteUpdateAsync(update => update
                        .Set(item => item.Email, adminUser.Email)
                        .Set(item => item.NormalizedEmail, adminUser.NormalizedEmail)
                        .Set(item => item.EmailConfirmed, adminUser.EmailConfirmed)
                        .Set(item => item.UpdatedTime, adminUser.UpdatedTime),
                        cancellationToken: cancellationToken);
            }
        }

        var hasSuperAdminRole = await context.UserRoles.AnyAsync(
            item => item.UserId == adminUser.Id && item.RoleId == superAdminRole.Id,
            cancellationToken);

        if (!hasSuperAdminRole)
        {
            await context.UserRoles.InsertAsync(
                new UserRole { UserId = adminUser.Id, RoleId = superAdminRole.Id },
                returning: false,
                cancellationToken: cancellationToken);
        }
    }

    private static async Task<User?> FindAdminUserAsync(
        DefaultDbContext context,
        string adminUserName,
        string normalizedAdminUserName,
        string adminEmail,
        string normalizedAdminEmail,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var adminUser = await context.Users
            .Where(u => u.NormalizedEmail == normalizedAdminEmail)
            .OrderBy(u => u.CreatedTime)
            .ThenBy(u => u.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (adminUser != null)
        {
            return adminUser;
        }

        adminUser = await context.Users
            .Where(u => u.Email == adminEmail || (u.Email != null && u.Email.ToUpper() == normalizedAdminEmail))
            .OrderBy(u => u.CreatedTime)
            .ThenBy(u => u.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (adminUser != null)
        {
            return adminUser;
        }

        var legacyAdminCandidates = await context.Users
            .Where(u => u.NormalizedUserName == normalizedAdminUserName || u.UserName == adminUserName)
            .OrderBy(u => u.CreatedTime)
            .ThenBy(u => u.Id)
            .Take(2)
            .ToListAsync(cancellationToken);

        if (legacyAdminCandidates.Count == 1)
        {
            return legacyAdminCandidates[0];
        }

        if (legacyAdminCandidates.Count > 1)
        {
            logger.LogWarning(
                "Multiple legacy admin candidates matched username {AdminUserName}. A dedicated default admin account will be created using email {AdminEmail} instead of mutating an arbitrary user.",
                adminUserName,
                adminEmail);
        }

        return null;
    }

    private static async Task SeedOAuthDataAsync(
        DefaultDbContext context,
        IConfiguration configuration,
        IHostEnvironment hostEnvironment,
        CancellationToken cancellationToken)
    {
        var defaultScopes = new List<(string Name, string DisplayName, string Description, bool Required)>
        {
            ("openid", "OpenID", "OpenID Connect身份认证", true),
            ("profile", "Profile", "用户基本信息", false),
            ("email", "Email", "用户邮箱地址", false),
            ("offline_access", "Offline Access", "离线访问权限(刷新令牌)", false),
            ("SampleAPI", "SampleAPI", "示例API访问权限", false)
        };

        foreach (var (name, displayName, description, required) in defaultScopes)
        {
            var scopeExists = await context.ApiScopes.AnyAsync(s => s.Name == name, cancellationToken);
            if (!scopeExists)
            {
                var scope = new ApiScope
                {
                    Name = name,
                    DisplayName = displayName,
                    Description = description,
                    Required = required,
                    Emphasize = required
                };
                await context.ApiScopes.InsertAsync(scope, returning: false, cancellationToken: cancellationToken);
            }
        }

        var defaultResource = await context.ApiResources.FirstOrDefaultAsync(
            r => r.Name == "SampleAPI",
            cancellationToken);
        if (defaultResource == null)
        {
            defaultResource = new ApiResource
            {
                Name = "SampleAPI",
                DisplayName = "SampleAPI",
                Description = "示例API资源",
            };
            await context.ApiResources.InsertAsync(defaultResource, returning: false, cancellationToken: cancellationToken);
        }

        var openidScope = await context.ApiScopes.FirstAsync(s => s.Name == "openid", cancellationToken);
        var profileScope = await context.ApiScopes.FirstAsync(s => s.Name == "profile", cancellationToken);
        var emailScope = await context.ApiScopes.FirstAsync(s => s.Name == "email", cancellationToken);
        var offlineAccessScope = await context.ApiScopes.FirstAsync(s => s.Name == "offline_access", cancellationToken);
        var sampleApiScope = await context.ApiScopes.FirstAsync(s => s.Name == "SampleAPI", cancellationToken);

        var adminWebClientId = "AdminWebClient";
        var adminWebClientRedirectUris = GetAdminWebClientRedirectUris(configuration, hostEnvironment);
        var adminWebClientPostLogoutRedirectUris = GetAdminWebClientPostLogoutRedirectUris(configuration, hostEnvironment);
        var adminWebClientExists = await context.Clients.AnyAsync(
            c => c.ClientIdentifier == adminWebClientId,
            cancellationToken);

        if (!adminWebClientExists)
        {
            var adminWebClient = new Client
            {
                ClientId = adminWebClientId,
                DisplayName = "管理后台客户端",
                Description = "IAM 管理后台专用单页应用客户端，支持OIDC授权码流程+PKCE",
                Type = ClientType.Public,
                ApplicationType = ApplicationType.Spa,
                RequirePkce = true,
                ConsentType = ConsentType.Implicit,
                RedirectUris = [.. adminWebClientRedirectUris],
                PostLogoutRedirectUris = [.. adminWebClientPostLogoutRedirectUris],
            };

            await context.Clients.InsertAsync(adminWebClient, returning: false, cancellationToken: cancellationToken);

            var adminWebClientScopes = new[]
            {
                new ClientScope { ClientId = adminWebClient.Id, ScopeId = openidScope.Id },
                new ClientScope { ClientId = adminWebClient.Id, ScopeId = profileScope.Id },
                new ClientScope { ClientId = adminWebClient.Id, ScopeId = emailScope.Id },
                new ClientScope { ClientId = adminWebClient.Id, ScopeId = offlineAccessScope.Id }
            };
            await context.ClientScopes.BulkInsertAsync(adminWebClientScopes, cancellationToken: cancellationToken);
        }
        else
        {
            var adminWebClient = await context.Clients.FirstAsync(
                c => c.ClientIdentifier == adminWebClientId,
                cancellationToken);
            var updated = false;

            foreach (var redirectUri in adminWebClientRedirectUris)
            {
                if (!adminWebClient.RedirectUris.Contains(redirectUri, StringComparer.OrdinalIgnoreCase))
                {
                    adminWebClient.RedirectUriValues = [.. adminWebClient.RedirectUriValues, redirectUri];
                    updated = true;
                }
            }

            foreach (var redirectUri in adminWebClientPostLogoutRedirectUris)
            {
                if (!adminWebClient.PostLogoutRedirectUris.Contains(redirectUri, StringComparer.OrdinalIgnoreCase))
                {
                    adminWebClient.PostLogoutRedirectUriValues = [.. adminWebClient.PostLogoutRedirectUriValues, redirectUri];
                    updated = true;
                }
            }

            if (updated)
            {
                await context.Clients
                    .Where(item => item.Id == adminWebClient.Id)
                    .ExecuteUpdateAsync(update => update
                        .Set(item => item.RedirectUriValues, adminWebClient.RedirectUriValues)
                        .Set(item => item.PostLogoutRedirectUriValues, adminWebClient.PostLogoutRedirectUriValues),
                        cancellationToken: cancellationToken);
            }

            var existingAdminWebScopeIds = await context.ClientScopes
                .Where(cs => cs.ClientId == adminWebClient.Id)
                .Select(cs => cs.ScopeId)
                .ToScalarListAsync(cancellationToken);

            var requiredAdminWebScopeIds = new[]
            {
                openidScope.Id,
                profileScope.Id,
                emailScope.Id,
                offlineAccessScope.Id,
            };

            var missingAdminWebScopes = requiredAdminWebScopeIds
                .Except(existingAdminWebScopeIds)
                .Select(scopeId => new ClientScope { ClientId = adminWebClient.Id, ScopeId = scopeId })
                .ToList();

            if (missingAdminWebScopes.Count > 0)
            {
                await context.ClientScopes.BulkInsertAsync(missingAdminWebScopes, cancellationToken: cancellationToken);
            }
        }

        var frontSampleClientId = "FrontSampleClient";
        var frontSampleClientRedirectUris = new[]
        {
            "http://localhost:4201",
            "https://localhost:4201",
            "http://localhost:4201/auth/callback",
            "https://localhost:4201/auth/callback"
        };
        var frontSampleClientPostLogoutRedirectUris = new[]
        {
            "http://localhost:4201",
            "https://localhost:4201"
        };
        var frontSampleClientExists = await context.Clients.AnyAsync(
            c => c.ClientIdentifier == frontSampleClientId,
            cancellationToken);

        if (!frontSampleClientExists)
        {
            var frontSampleClient = new Client
            {
                ClientId = frontSampleClientId,
                DisplayName = "示例前端客户端",
                Description = "示例前端单页应用客户端，支持OIDC授权码流程+PKCE",
                Type = ClientType.Public,
                ApplicationType = ApplicationType.Spa,
                RequirePkce = true,
                ConsentType = ConsentType.Implicit,
                RedirectUris = [.. frontSampleClientRedirectUris],
                PostLogoutRedirectUris = [.. frontSampleClientPostLogoutRedirectUris],
            };

            await context.Clients.InsertAsync(frontSampleClient, returning: false, cancellationToken: cancellationToken);

            var frontSampleClientScopes = new[]
            {
                new ClientScope { ClientId = frontSampleClient.Id, ScopeId = openidScope.Id },
                new ClientScope { ClientId = frontSampleClient.Id, ScopeId = profileScope.Id },
                new ClientScope { ClientId = frontSampleClient.Id, ScopeId = emailScope.Id },
                new ClientScope { ClientId = frontSampleClient.Id, ScopeId = offlineAccessScope.Id },
                new ClientScope { ClientId = frontSampleClient.Id, ScopeId = sampleApiScope.Id }
            };
            var frontSampleClientResources = new[]
            {
                new ClientResource { ClientId = frontSampleClient.Id, ApiResourceId = defaultResource.Id }
            };
            await context.ClientResources.BulkInsertAsync(frontSampleClientResources, cancellationToken: cancellationToken);
            await context.ClientScopes.BulkInsertAsync(frontSampleClientScopes, cancellationToken: cancellationToken);
        }
        else
        {
            var frontSampleClient = await context.Clients.FirstAsync(
                c => c.ClientIdentifier == frontSampleClientId,
                cancellationToken);
            var updated = false;

            foreach (var redirectUri in frontSampleClientRedirectUris)
            {
                if (!frontSampleClient.RedirectUris.Contains(redirectUri, StringComparer.OrdinalIgnoreCase))
                {
                    frontSampleClient.RedirectUriValues = [.. frontSampleClient.RedirectUriValues, redirectUri];
                    updated = true;
                }
            }

            foreach (var redirectUri in frontSampleClientPostLogoutRedirectUris)
            {
                if (!frontSampleClient.PostLogoutRedirectUris.Contains(redirectUri, StringComparer.OrdinalIgnoreCase))
                {
                    frontSampleClient.PostLogoutRedirectUriValues = [.. frontSampleClient.PostLogoutRedirectUriValues, redirectUri];
                    updated = true;
                }
            }

            if (updated)
            {
                await context.Clients
                    .Where(item => item.Id == frontSampleClient.Id)
                    .ExecuteUpdateAsync(update => update
                        .Set(item => item.RedirectUriValues, frontSampleClient.RedirectUriValues)
                        .Set(item => item.PostLogoutRedirectUriValues, frontSampleClient.PostLogoutRedirectUriValues),
                        cancellationToken: cancellationToken);
            }

            var existingFrontSampleScopeIds = await context.ClientScopes
                .Where(cs => cs.ClientId == frontSampleClient.Id)
                .Select(cs => cs.ScopeId)
                .ToScalarListAsync(cancellationToken);

            var requiredFrontSampleScopeIds = new[]
            {
                openidScope.Id,
                profileScope.Id,
                emailScope.Id,
                offlineAccessScope.Id,
                sampleApiScope.Id,
            };

            var missingFrontSampleScopes = requiredFrontSampleScopeIds
                .Except(existingFrontSampleScopeIds)
                .Select(scopeId => new ClientScope { ClientId = frontSampleClient.Id, ScopeId = scopeId })
                .ToList();

            if (missingFrontSampleScopes.Count > 0)
            {
                await context.ClientScopes.BulkInsertAsync(missingFrontSampleScopes, cancellationToken: cancellationToken);
            }

            var hasDefaultResource = await context.ClientResources.AnyAsync(
                cr => cr.ClientId == frontSampleClient.Id && cr.ApiResourceId == defaultResource.Id,
                cancellationToken);

            if (!hasDefaultResource)
            {
                await context.ClientResources.InsertAsync(new ClientResource
                {
                    ClientId = frontSampleClient.Id,
                    ApiResourceId = defaultResource.Id,
                }, returning: false, cancellationToken: cancellationToken);
            }
        }

        var apiClientId = "ApiService";
        var apiClientExists = await context.Set<Client>().AnyAsync(
            c => c.ClientIdentifier == apiClientId,
            cancellationToken);

        if (!apiClientExists)
        {
            var apiClientSecret = "ApiClient_Secret_2025";
            var salt = HashCrypto.BuildSalt();
            var apiClient = new Client
            {
                ClientId = apiClientId,
                SecretSalt = salt,
                SecretHash = HashCrypto.GeneratePwd(apiClientSecret, salt),
                DisplayName = "API客户端",
                Description = "默认的后端API服务客户端，支持客户端凭证流程",
                Type = ClientType.Confidential,
                ApplicationType = ApplicationType.Web,
                RequirePkce = false,
                ConsentType = ConsentType.Implicit,
            };

            await context.Clients.InsertAsync(apiClient, returning: false, cancellationToken: cancellationToken);

            var apiClientScopes = new[]
            {
                new ClientScope { ClientId = apiClient.Id, ScopeId = openidScope.Id },
                new ClientScope { ClientId = apiClient.Id, ScopeId = sampleApiScope.Id }
            };

            var apiClientResources = new[]
            {
                new ClientResource { ClientId = apiClient.Id, ApiResourceId = defaultResource.Id }
            };

            await context.ClientScopes.BulkInsertAsync(apiClientScopes, cancellationToken: cancellationToken);
            await context.ClientResources.BulkInsertAsync(apiClientResources, cancellationToken: cancellationToken);
        }
        else
        {
            var apiClient = await context.Clients.FirstAsync(
                c => c.ClientIdentifier == apiClientId,
                cancellationToken);
            var existingApiClientScopeIds = await context.ClientScopes
                .Where(cs => cs.ClientId == apiClient.Id)
                .Select(cs => cs.ScopeId)
                .ToScalarListAsync(cancellationToken);

            var requiredApiClientScopeIds = new[]
            {
                openidScope.Id,
                sampleApiScope.Id,
            };

            var missingApiClientScopes = requiredApiClientScopeIds
                .Except(existingApiClientScopeIds)
                .Select(scopeId => new ClientScope { ClientId = apiClient.Id, ScopeId = scopeId })
                .ToList();

            if (missingApiClientScopes.Count > 0)
            {
                await context.ClientScopes.BulkInsertAsync(missingApiClientScopes, cancellationToken: cancellationToken);
            }

            var hasDefaultResource = await context.ClientResources.AnyAsync(
                cr => cr.ClientId == apiClient.Id && cr.ApiResourceId == defaultResource.Id,
                cancellationToken);

            if (!hasDefaultResource)
            {
                await context.ClientResources.InsertAsync(new ClientResource
                {
                    ClientId = apiClient.Id,
                    ApiResourceId = defaultResource.Id,
                }, returning: false, cancellationToken: cancellationToken);
            }
        }
    }

    private static async Task SeedPermissionDataAsync(
        DefaultDbContext context,
        CancellationToken cancellationToken)
    {
        var adminClient = await context.Clients
            .FirstAsync(item => item.ClientIdentifier == PermissionSeedCatalog.AdminWebClientCode, cancellationToken);

        var seededPermissions = new Dictionary<string, Permission>(StringComparer.Ordinal);

        foreach (var rootSeed in PermissionSeedCatalog.AdminWebMenuPermissions)
        {
            await UpsertPermissionSeedAsync(
                context,
                rootSeed,
                adminClient.Id,
                adminClient.Id,
                null,
                seededPermissions,
                cancellationToken);
        }

        foreach (var businessSeed in PermissionSeedCatalog.DefaultBusinessPermissions)
        {
            await UpsertPermissionSeedAsync(
                context,
                businessSeed,
                null,
                adminClient.Id,
                null,
                seededPermissions,
                cancellationToken);
        }

        var adminRoleIds = await context.Roles
            .Where(item => item.Name == WebConst.SuperAdmin || item.Name == WebConst.AdminUser)
            .Select(item => item.Id)
            .ToScalarListAsync(cancellationToken);

        var allPermissionIds = await context.Permissions
            .Select(item => item.Id)
            .ToScalarListAsync(cancellationToken);

        foreach (var roleId in adminRoleIds)
        {
            await context.RolePermissions
                .Where(item => item.RoleId == roleId)
                .ExecuteDeleteAsync(cancellationToken: cancellationToken);

            if (allPermissionIds.Count > 0)
            {
                await context.RolePermissions.BulkInsertAsync(allPermissionIds.Select(permissionId => new RolePermission
                {
                    RoleId = roleId,
                    PermissionId = permissionId,
                }), cancellationToken: cancellationToken);
            }
        }
    }

    private static IReadOnlyList<string> GetAdminWebClientRedirectUris(
        IConfiguration configuration,
        IHostEnvironment hostEnvironment)
    {
        if (hostEnvironment.IsDevelopment())
        {
            return new[]
            {
                "http://localhost:4200",
                "https://localhost:4200",
                "http://localhost:4200/auth/callback",
                "https://localhost:4200/auth/callback"
            };
        }

        var baseOrigin = ResolveAdminWebClientBaseOrigin(configuration);
        return new[]
        {
            baseOrigin,
            $"{baseOrigin}/auth/callback",
        };
    }

    private static IReadOnlyList<string> GetAdminWebClientPostLogoutRedirectUris(
        IConfiguration configuration,
        IHostEnvironment hostEnvironment)
    {
        if (hostEnvironment.IsDevelopment())
        {
            return new[]
            {
                "http://localhost:4200",
                "https://localhost:4200"
            };
        }

        var baseOrigin = ResolveAdminWebClientBaseOrigin(configuration);
        return new[] { baseOrigin };
    }

    private static string ResolveAdminWebClientBaseOrigin(IConfiguration configuration)
    {
        var configuredOrigin = configuration["Authentication:Issuer"]
            ?? configuration["Authentication:PublicOrigin"];

        if (Uri.TryCreate(configuredOrigin, UriKind.Absolute, out var configuredUri))
        {
            return configuredUri.GetLeftPart(UriPartial.Authority);
        }

        var runtimePort = GetRuntimePort(configuration["ASPNETCORE_HTTP_PORTS"])
            ?? GetRuntimePort(configuration["ASPNETCORE_URLS"])
            ?? 8080;

        return $"http://localhost:{runtimePort}";
    }

    private static int? GetRuntimePort(string? rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return null;
        }

        foreach (var token in rawValue.Split([';', ',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(token, out var port))
            {
                return port;
            }

            if (Uri.TryCreate(token, UriKind.Absolute, out var uri) && uri.Port > 0)
            {
                return uri.Port;
            }
        }

        return null;
    }

    private static async Task<Role> EnsureRoleAsync(
        DefaultDbContext context,
        string roleName,
        string description,
        CancellationToken cancellationToken)
    {
        var normalizedRoleName = roleName.ToUpperInvariant();
        var role = await context.Roles.FirstOrDefaultAsync(
            item => item.NormalizedName == normalizedRoleName,
            cancellationToken);

        if (role != null)
        {
            return role;
        }

        role = new Role
        {
            Name = roleName,
            NormalizedName = normalizedRoleName,
            Description = description,
            ConcurrencyStamp = Guid.NewGuid().ToString(),
        };

        await context.Roles.InsertAsync(role, returning: false, cancellationToken: cancellationToken);
        return role;
    }

    private static async Task<Permission> UpsertPermissionSeedAsync(
        DefaultDbContext context,
        PermissionSeedDefinition seed,
        Guid? ownerClientId,
        Guid? attachToClientId,
        Permission? parent,
        Dictionary<string, Permission> lookup,
        CancellationToken cancellationToken)
    {
        var isNewPermission = false;
        if (!lookup.TryGetValue(seed.Code, out var permission))
        {
            var existingPermission = await context.Permissions
                .FirstOrDefaultAsync(item => item.Code == seed.Code, cancellationToken);
            permission = existingPermission ?? new Permission { Code = seed.Code, Name = seed.Name };
            isNewPermission = existingPermission is null;

            lookup[seed.Code] = permission;
            if (isNewPermission)
            {
                permission.Id = Guid.CreateVersion7();
            }
        }

        permission.Name = seed.Name;
        permission.Type = seed.Type;
        permission.Path = seed.Path;
        permission.Parent = parent;
        permission.ParentId = parent?.Id;
        permission.OwnedClientId = ownerClientId;
        permission.UpdatedTime = DateTimeOffset.UtcNow;
        permission.IsDeleted = false;
        if (isNewPermission)
        {
            await context.Permissions.InsertAsync(permission, returning: false, cancellationToken);
        }
        else
        {
            await context.Permissions
                .Where(item => item.Id == permission.Id)
                .ExecuteUpdateAsync(update => update
                    .Set(item => item.Name, permission.Name)
                    .Set(item => item.Type, permission.Type)
                    .Set(item => item.Path, permission.Path)
                    .Set(item => item.ParentId, permission.ParentId)
                    .Set(item => item.OwnedClientId, permission.OwnedClientId)
                    .Set(item => item.IsDeleted, false)
                    .Set(item => item.UpdatedTime, permission.UpdatedTime),
                    cancellationToken: cancellationToken);
        }

        if (attachToClientId.HasValue && !await context.ClientPermissions
            .Where(item => item.ClientId == attachToClientId && item.PermissionId == permission.Id)
            .AnyAsync(cancellationToken))
        {
            await context.ClientPermissions.InsertAsync(new ClientPermission
            {
                ClientId = attachToClientId.Value,
                PermissionId = permission.Id,
            }, returning: false, cancellationToken);
        }

        foreach (var child in seed.Children)
        {
            await UpsertPermissionSeedAsync(
                context,
                child,
                ownerClientId,
                attachToClientId,
                permission,
                lookup,
                cancellationToken);
        }

        return permission;
    }
}
