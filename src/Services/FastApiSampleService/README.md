# FastAPI + Jinja2 IAM BFF 示例

此示例使用 Authlib 的 Starlette 集成作为服务端 OIDC 客户端。浏览器只获得 `HttpOnly` 的 BFF 会话 Cookie；访问令牌保存在服务端进程的示例存储中，不通过 HTML 或浏览器 API 返回。

## IAM 客户端登记

AppHost 的开发环境自动登记独立的机密客户端；手动运行或在其他环境部署时，请在 IAM 中登记：

- Client ID：`FastApiBffSampleClient`
- 类型：Confidential
- Authorization Code + PKCE（S256）
- Redirect URI：AppHost 使用 `https://localhost:4301/auth/callback`；手动运行使用 `http://localhost:4301/auth/callback`。
- Post logout redirect URI：AppHost 使用 `https://localhost:4301/`；手动运行使用 `http://localhost:4301/`。
- Scope：`openid profile email ReactSampleAPI`（如不调用示例 API 可移除 `ReactSampleAPI`）
- 客户端关联 API resource：`ReactSampleAPI`，确保下游 API 所需 audience 与 scope 均正确；该资源是 IAM 的开发环境示例种子，其他环境需要自行创建。

当前 IAM 的 token endpoint 从表单读取 `client_id` 和 `client_secret`，因此代码明确使用 `client_secret_post`。独立部署必须通过安全配置提供 `IAM_CLIENT_SECRET` 和随机的 `SESSION_SECRET`；不要把生产密钥写入模板、前端或版本库。

## 运行

需要 Python 3.11+。在本目录创建虚拟环境并安装依赖：

### 通过 Aspire AppHost 启动（推荐本地测试）

AppHost 已将 FastAPI 注册为 `FastApiSampleService` 资源，地址为 `https://localhost:4301`。本地 Run 模式会自动使用开发测试客户端 `FastApiBffSampleClient` 及默认测试密钥，并由 IAM 初始化数据自动创建该客户端；生产发布模式不注册 FastAPI 资源，也不会使用这些默认值。已有客户端密钥不一致时，可通过 `FastApi:ClientSecret` 覆盖本地默认值。浏览器和 Python 进程需要信任本机开发证书。

在仓库根目录执行：

```powershell
# 本地 Run 模式可直接启动。
aspire start
```

在 Aspire Dashboard 中等待 `FastApiSampleService` 变为 Running，打开其 HTTPS 地址即可测试登录。默认密钥是公开的本地测试值，不能用于生产。若客户端已存在，初始化不会修改其配置或密钥；可在启动 AppHost 前设置 `FastApi__ClientSecret` 和 `FastApi__SessionSecret` 覆盖本地默认值，其中客户端密钥必须与 IAM 中已有密钥一致。

### 手动启动

```powershell
& python -m venv .venv
& .\.venv\Scripts\python -m pip install -e .
```

`.env.example` 仅是配置参考，程序不会自动加载 `.env`。在当前 PowerShell 会话中显式设置配置后启动：

如需调用示例 API，使用下面的完整 scope 并在 IAM 关联对应 API resource。

```powershell
$env:IAM_ISSUER = 'https://localhost:9900'
$env:IAM_CLIENT_ID = 'FastApiBffSampleClient'
$env:IAM_CLIENT_SECRET = 'replace-with-secret-from-iam'
$env:IAM_SCOPE = 'openid profile email ReactSampleAPI'
$env:API_URL = 'https://localhost:9002'
$env:API_VERIFY_TLS = 'false' # 仅本地自签名证书；生产必须为 true
$env:APP_ORIGIN = 'http://localhost:4301'
$env:IAM_POST_LOGOUT_REDIRECT_URI = 'http://localhost:4301/'
$env:SESSION_SECRET = 'replace-with-a-random-secret'
$env:COOKIE_SECURE = 'false' # 本地 HTTP；生产 HTTPS 必须为 true
& .\.venv\Scripts\python -m uvicorn app:app --host 127.0.0.1 --port 4301
```

开发环境可使用 `COOKIE_SECURE=false`；生产 HTTPS 必须设置 `COOKIE_SECURE=true` 和 `API_VERIFY_TLS=true`，并通过密钥管理系统提供 `SESSION_SECRET` 和 `IAM_CLIENT_SECRET`。示例的 `_sessions` 是进程内存储，服务端会检查 `expires_at` 并回收过期会话，重启会使会话失效；多实例部署应替换为 Redis 或数据库，并设置会话过期、撤销和并发控制。注销使用 POST 和服务端随机 CSRF token。

登录回调固定由 `APP_ORIGIN` 拼接 `/auth/callback`，不信任请求 Host。Authlib 1.9.11+ 的 `OAuth(cache=...)` 使用服务端短期缓存保存 state、PKCE verifier 和 nonce；签名 Cookie 只保存 Authlib 的会话绑定标记，避免把 verifier 放进可读取的 Cookie。示例缓存仍是进程内存，多实例部署应替换为 Redis/数据库。登录流程使用 IAM Discovery、Authorization Code、PKCE S256、state、nonce 和 Authlib 的 ID Token 校验；没有 Authlib 已验证的身份声明时，回调会显示可恢复错误，不会用未验证的 UserInfo 建立会话。`GET /api/protected` 由 BFF 在服务端携带 Access Token 调用 `API_URL/api/protected`，浏览器只收到 BFF 转发的响应，不会收到 IAM Access Token。登出默认只清除本地 BFF 会话；设置 `IAM_GLOBAL_LOGOUT=true` 时会跳转 IAM `/connect/logout`，仍需以 IAM 登记的回调地址为准。当前 IAM 不提供跨站登出广播或令牌即时失效保证。

已通过本地真实 IAM 登录、与其他示例复用同一浏览器的 SSO 会话及受保护 API 调用；测试范围和未覆盖项见 [PT0006](../../../docs/Development/V1/PT0006-BffSamples.md)。此示例不宣称已完成生产安全审计。
