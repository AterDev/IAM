# ASP.NET Core BFF IAM 示例

这是一个服务端渲染的最小 BFF 示例，使用 ASP.NET Core 官方 `Microsoft.AspNetCore.Authentication.OpenIdConnect` middleware，以 Authorization Code + PKCE 接入 IAM。浏览器只保存 `Secure`、`HttpOnly`、`SameSite=Lax` 会话 Cookie；Access Token 和 Refresh Token 保存在服务端票据存储中。

## IAM 客户端注册

请在 IAM 中注册独立的机密客户端 `AspNetBffSampleClient`，并登记：

- 登录回调：`https://localhost:9040/signin-oidc`
- 登出回调：`https://localhost:9040/`
- 类型：Confidential Web
- PKCE：S256
- Scope：`openid profile email ReactSampleAPI`（如需刷新令牌，先确认 IAM 客户端已授权 `offline_access`，再评估轮换和重放检测）
- 客户端关联 API resource：`ReactSampleAPI`，确保下游 API 所需 audience 与 scope 均正确；该资源是 IAM 的开发环境示例种子，其他环境需要自行创建。
- 下游 API：`https://localhost:9002/api/protected`（可通过 `Bff:DownstreamApi` 修改）

必须显式配置 `Bff:PublicOrigin` 为应用的 HTTPS 公网地址；示例不会使用不受信任的 `Host` 请求头生成 OAuth 回调或登出地址。

当前 IAM 的 token endpoint 实际从表单读取 `client_id` / `client_secret`；示例已通过真实授权码交换验证。示例不把 secret 提交到仓库，生产环境请使用 user-secrets、环境变量或密钥管理服务：

当前 IAM 的授权端点仅接受 query 响应模式；示例将 OIDC `ResponseMode` 设为 `query`。公开地址与回调拼接时不能产生多余的斜杠。

```powershell
$env:Authentication__ClientSecret = '<secret>'
dotnet run --project .\AspNetBffSampleService.csproj --urls https://localhost:9040
```

访问 `https://localhost:9040/account/login`。`/api/iam-userinfo` 由 BFF 使用服务端保存的 Access Token 调用 IAM UserInfo；`/api/downstream` 由 BFF 携带令牌调用配置的受保护 API，两个接口都不把令牌返回给浏览器。

本示例使用进程内票据存储，重启会使会话失效；生产环境应替换为受保护的分布式票据存储，并配置密钥轮换、CSRF 防护、CSP、短会话及刷新令牌轮换策略。完整浏览器联调需要运行 IAM、登记客户端和配置 HTTPS 证书。原生 AOT 示例的真实 IAM 登录及受保护 API 调用已验证，范围见 [PT0006](../../../docs/Development/V1/PT0006-BffSamples.md)。

默认使用 ASP.NET Core Data Protection 的密钥目录；容器或多实例部署必须配置持久化、受保护且所有实例共享的密钥目录（`DataProtection:KeyDirectory`），不能把密钥目录提交到仓库。登出是 POST 请求并带 antiforgery token；下游地址只接受配置中的绝对 HTTPS URL，不从请求参数读取。
