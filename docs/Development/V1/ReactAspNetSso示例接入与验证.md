# React + ASP.NET Core 跨站 SSO 示例接入与验证

本文档对应 V1 的 `PD0005` / `PT0005`。示例已通过核心端到端测试，未注册回调地址的拒绝也已验证；用户拒绝授权、过期或刷新令牌、注销联动和 Native AOT 原生产物运行仍未完成验证。

## 目标链路

示例使用现有 Angular 站点 A（`http://localhost:4201`）、新增 React 站点 B（`http://127.0.0.1:4202`）、现有 Angular API（规划地址 `https://localhost:9001`）和新增 ASP.NET Core React API（`https://localhost:9002`）。这里用 `localhost` 与 `127.0.0.1` 区分本地浏览器来源，验证两个站点各自的回调和本地令牌状态；它不等同于生产环境的真实跨顶级域部署。站点 A 使用现有 `FrontSampleClient` 调用 Angular API 的 `SampleAPI`，站点 B 使用独立的 `ReactSampleClient` 调用 React API 的 `ReactSampleAPI`；两个站点都把 IAM（`https://localhost:9900`）作为 OIDC Authority。站点 A 登录后，站点 B 再跳转 IAM 的 `/connect/authorize` 时，IAM 可以复用自己的 SSO 会话 Cookie，从而免去再次输入密码；站点 B 仍然要完成自己的授权码回调、PKCE 校验和本地令牌建立。

```text
Angular 站点 A ── Authorization Code + PKCE ──> IAM
   │                                      │
   └──────────── Bearer token ───────────> Angular API :9001

React 站点 B ── Authorization Code + PKCE ──> IAM（复用 IAM SSO 会话）
   │                                      │
   └──────────── Bearer token ───────────> React API :9002
```

## 本地运行

在仓库根目录执行：

```powershell
aspire start --non-interactive
```

然后访问：

- Aspire Dashboard：`https://localhost:17100`
- Angular 站点 A：`http://localhost:4201`
- React 站点 B：`http://127.0.0.1:4202`（首次访问会自动跳转 IAM 授权）
- IAM：`https://localhost:9900`
- Angular API：`https://localhost:9001`
- React API：`https://localhost:9002`

全新开发数据库初始化时使用 `admin@default.com / Perigon.2026`。这组账号只适用于首次初始化；如果数据库中已有该账户，初始化不会重置其密码。首次使用 `ReactSampleClient` 还需要完成该客户端自己的授权确认，即使同一浏览器已经通过 Angular 站点登录。

## IAM 客户端配置

每个浏览器站点都应注册独立客户端，当前规划为 `FrontSampleClient` 和 `ReactSampleClient`。React 示例 API 和 IAM 的开发地址分别规划为 `https://localhost:9002` 和 `https://localhost:9900`。

| 配置 | 站点 A | 站点 B |
|---|---|---|
| ClientId | `FrontSampleClient` | `ReactSampleClient` |
| 类型 | Public | Public |
| 应用类型 | SPA | SPA |
| PKCE | 必须启用，S256 | 必须启用，S256 |
| 首次授权 | 由现有客户端配置决定 | 首次使用需完成 `ReactSampleClient` 自己的授权确认 |
| RedirectUris | `http://localhost:4201/auth/callback` | `http://127.0.0.1:4202/auth/callback` |
| PostLogoutRedirectUris | `http://localhost:4201` | `http://127.0.0.1:4202` |
| Scope | `openid profile email offline_access SampleAPI` | `openid profile email ReactSampleAPI` |
| API Resource | `SampleAPI`（现有示例资源） | `ReactSampleAPI` |

SPA 不得配置或保存 client secret。API 如使用机密客户端凭据，凭据只放在服务端配置或 Aspire secret parameter 中。

开发初始化只在 `ReactSampleClient` 不存在时创建客户端、scope/resource 及关联关系；已有客户端不会被默认种子覆盖。Client 实体的客户端标识、重定向 URI 和登出 URI 列映射已与现有迁移保持一致。授权确认不信任客户端提交的 `consent_granted=true`，仅依据 IAM 服务端授权记录决定是否跳过确认。

## 四类地址和会话的区别

- Redirect URI：IAM 授权完成后允许回跳的精确地址，包含协议、主机、端口和路径；它不等于 CORS。
- CORS AllowedOrigins：浏览器脚本直接调用 IAM 或 API 时允许的来源，例如站点 A/B 的 origin；不包含回调路径，也不能用来代替 Redirect URI。
- 站点本地会话：各站点 OIDC 客户端在本站保存的授权状态、PKCE verifier 和令牌缓存。站点 A/B 各自独立，不能互相读取。
- IAM SSO 会话：登录中心域上的会话 Cookie。它让站点 B 的新授权请求可以免密完成，但不会把站点 A 的 Access Token 复制给站点 B。
- Access Token/Refresh Token：发给具体 client 和 resource 的令牌。API 只接受符合 Authority、Audience/Resource、scope 和有效期要求的 Access Token。当前 API 的 JWT 验证不等于实时撤销检查；令牌撤销后的即时失效能力需单独验证，不能默认宣称已实现。
- 授权请求参数：`response_type`、`client_id`、`redirect_uri`、`scope`、PKCE 等参数通过标准 query 绑定读取；这保证浏览器跳转到 `/connect/authorize` 时不会按 JSON body 解析。
- JWKS 公钥：发现端点和服务端签名解析兼容 PKCS#1 与 SubjectPublicKeyInfo（SPKI）格式；公钥恢复已验证，但不替代完整 API 令牌调用验证。

## 单点登录与令牌

站点 A 和 B 分别保存自己的 OIDC 状态及令牌，不共享 JWT。B 首次访问时通过顶层浏览器跳转向 IAM 发起自己的授权码 + PKCE 请求；IAM 使用登录中心的会话 Cookie 识别用户，验证 B 的客户端和回调地址，并按需要要求授权确认。B 再以一次性授权码和 PKCE verifier 换取自己的令牌。相同用户在两站的 `sub` 相同，但令牌的 `client_id`、受众和 scope 可以不同。React API 要求 `ReactSampleAPI` audience 和 scope；Angular 的 `SampleAPI` 令牌访问它会返回 401。

当前授权码流程的令牌内容以 `TokenManager.GenerateTokensAsync` 和 `OAuthService.GenerateToken` 为准：

| 令牌 | 用途与当前内容 |
|---|---|
| Access Token | Bearer JWT，用于调用 API；包含签发者 `iss`、客户端 `client_id`、用户 `sub`、用户名、可用时的邮箱、角色、客户端关联的资源受众 `aud`、scope、可用时的 `sid`，以及 `iat`、`nbf`、`exp`。还会加入配置的默认受众，开发配置为 `IAM.SELF`。当前有效期 1 小时。 |
| ID Token | 前端确认用户身份；`aud` 是对应前端的 ClientId，包含 `sub`、用户名、可用时的邮箱、角色、`sid` 和请求中的 `nonce`，以及签发者与时间声明。当前有效期 1 小时。 |
| Refresh Token | 当前实现返回引用型令牌，数据库记录有效期为 30 天。Angular 示例请求 `offline_access` 并配置自动续期；React 示例未启用自动续期，过期后重新发起授权。 |

JWT 使用 RS256 签名，头部带 `kid`。JWT 可被解码，签名并不加密内容，不应放入密码等敏感信息。当前令牌签发实现会生成 Refresh Token，即使 React 示例未请求 `offline_access`；生产使用前应评估并限制其签发与保管策略。React 示例使用浏览器 localStorage 保存登录状态和令牌，生产系统应结合 XSS 风险评估存储方案。

## 验证流程

1. 启动 AppHost，确认 IAM/API、Angular 站点 A、React 站点 B 的资源均健康；使用实际 Aspire 输出的 URL 替换本文档规划值。
2. 清理浏览器中现有示例站点和 IAM 状态，访问 Angular 站点 A，点击登录，确认请求的 client id 是 `FrontSampleClient`，回调地址精确匹配 `http://localhost:4201/auth/callback`。
3. 使用默认管理员或项目实际配置的测试账号登录；确认站点 A 能显示用户信息，并用 Access Token 调用 `https://localhost:9001` Angular API 的受保护端点。
4. 在同一浏览器会话首次打开 React 站点 B；确认页面自动跳转授权端点，请求的 client id 是 `ReactSampleClient`，IAM 复用已有 SSO 会话而不再次要求密码，B 完成自己的回调并调用 `https://localhost:9002` React API。
5. 在浏览器开发者工具中确认 A/B 没有共享前端 token 存储；两站分别持有自己的授权结果。
6. 分别注销站点本地会话和调用 IAM 全局注销，记录实际响应和后续授权结果。当前文档不预设 IAM 已提供跨站注销广播，也不预设 API 能实时识别已撤销 JWT；两项都必须以实际验证结果记录。

## 当前验证状态

已验证：Angular 站点完成登录并显示已登录；同一浏览器访问 React 站点时无需再次输入密码，React 显示用户 `admin`，首次使用 `ReactSampleClient` 仍显示该客户端自己的授权确认；React 受保护 API 返回 200；匿名请求返回 401；使用 Angular `SampleAPI` token 调用 React API 返回 401；Angular `GET /api/Permissions/user-permissions` 返回 200；允许与不允许的 CORS 来源均符合预期；JWKS RSA 公钥发布正常。React 注销返回 React 首页并显示未登录，再次授权要求重新输入 IAM 密码；未注册 `redirect_uri` 返回 `invalid_request`。

已验证授权确认安全回归：未授权 `AdminWebClient` 的有效授权请求即使携带 `consent_granted=true`，登录后仍进入授权确认。仍待验证：用户拒绝授权、过期令牌、刷新令牌和 IAM 全局注销的完整失败/联动路径。当前站点注销不会立即清除其他站点已有的 Access Token/Refresh Token；没有跨站全局注销广播或 JWT 撤销后的实时失效结论。React API 最终 AOT publish 已通过；IAM 授权确认修复后的 publish 已退出 0，但 win-x64 Native AOT 原生产物尚未运行，暂不标记为 AOT 运行验证通过。

React API 最终代码的 Native AOT 发布已通过；IAM 授权确认修复后的 Native AOT 发布也已退出码为 0。以下命令对应两项发布结果：

```powershell
dotnet publish src/Services/ApiService/ApiService.csproj -c Release -r win-x64 --self-contained true --nologo -v:q
dotnet publish src/Services/ReactApiSampleService/ReactApiSampleService.csproj -c Release -r win-x64 --self-contained true --nologo -v:q
```

IAM 发布过程中仍有既有 `Microsoft.Extensions.Caching.Hybrid` 的 `IL2026`、`IL3053`、`IL2104` 警告。两项 win-x64 Native AOT 原生产物均尚未运行，因此不把 AOT 运行验证标记为通过。

## 失败路径

| 场景 | 预期现象 | 排查 |
|---|---|---|
| Redirect URI 不匹配 | IAM 返回 redirect/invalid request 错误 | 检查协议、主机、端口、路径和客户端注册是否完全一致 |
| CORS 未包含站点 origin | 浏览器阻止跨源请求 | 检查 `Cors:AllowedOrigins`；不要把回调路径填入白名单 |
| 缺少 scope | API 返回 403 或 scope 错误 | 检查客户端授权 scope、API resource 和 token claims |
| Audience/Resource 错误 | API 返回 401 | 检查 API 的 Authority 与 Audiences，以及 IAM resource 配置 |
| 令牌过期 | API 返回 401 | 清理本地令牌并重新走授权 |
| 令牌撤销 | 结果取决于 API 是否执行实时撤销检查，不能预设立即 401 | 单独记录撤销端点、API JWT 校验和刷新令牌行为 |
| 用户拒绝授权 | 回调携带授权错误 | 前端显示可恢复错误，不把拒绝当作登录成功 |
| B 站点再次要求密码 | SSO 未复用 | 检查是否为同一 IAM Authority、IAM Cookie、浏览器隐私策略或已全局注销 |

注销验证需区分当前站点和其他站点：当前 React 站点的本地状态与 IAM 登录会话已验证会被清理；其他站点已经持有的令牌不会因此立即从浏览器或 API 侧清除，跨站广播和实时撤销仍待实现或验证。

## 生产化注意事项

本地 `localhost` 与 `127.0.0.1` 只是跨主机来源验证，不代表真实不同域。生产环境的不同域网站不应通过共享站点 Cookie 实现统一登录；每个站点必须使用各自 HTTPS 域名、注册独立 OIDC client 和精确回调地址，统一依赖 IAM 的 Issuer、授权端点和 SSO 会话。生产环境还应使用严格 CORS、短生命周期 Access Token、安全刷新令牌策略和可审计的全局注销。本文档不宣称这些生产治理能力已全部实现。
