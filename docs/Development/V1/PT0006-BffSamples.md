# PT0006 ASP.NET Core 与 FastAPI SSO 示例

- 迭代：V1
- 来源：[PD0006](../../UserStory/V1/PD0006-BffSamples.md)
- 状态：done，进度 6/6

- [x] TASK-001：实现 ASP.NET Core 机密 OIDC 客户端与服务端会话，完成构建和独立 smoke 验证（REQ-001～003）；真实登录由 TASK-004 验证。
- [x] TASK-002：实现 FastAPI + Jinja2 机密 OIDC 客户端与服务端会话，完成依赖和独立 smoke 验证（REQ-001～003）；真实登录由 TASK-004 验证。
- [x] TASK-003：说明客户端注册、回调、配置及运行步骤，更新 README 与 usage（REQ-002、004，SC-004）。
- [x] TASK-004：验证 IAM 联调与失败路径，记录准确命令、覆盖和 AOT 影响（REQ-004，SC-001～004）。
- [x] TASK-005：将 FastAPI 纳入本地 AppHost，说明密钥及客户端配置并验证资源启动和登录（REQ-005）。
- [x] TASK-006：开发环境自动登记 FastAPI 客户端；验证真实登录、受保护 API 和其他示例复用 IAM 会话（REQ-006，SC-001～003）。

## 验证与 AOT

两个示例独立运行，不进入 IAM ApiService 的 Native AOT 发布闭包；本次修复了 IAM JWKS 可选字段序列化。ASP.NET Core 示例开启 RDG、源生成 JSON，其 win-x64 Native AOT 原生产物已完成真实 OIDC 登录、回调和下游 API 验证；IAM ApiService win-x64 Native AOT publish 通过，但该产物的真实登录运行未覆盖。FastAPI 不适用 .NET Native AOT。

## 实现与验证记录（2026-12-10）

- 2026-12-11：开发环境由 AppHost 向 IAM 与 FastAPI 注入同一个本地测试密钥，IAM 在客户端不存在时登记 `FastApiBffSampleClient` 并关联 OIDC scope 与 ReactSampleAPI resource；已有客户端不修改，生产发布不创建该示例。开发测试密钥是公开固定值，不能用于生产。
- 本机 `dotnet build src/AppHost/AppHost.csproj --no-restore --nologo -v:q`、`dotnet build src/Modules/IAMMod/IAMMod.csproj --no-restore --nologo -v:q` 通过；保留 NuGet 漏洞数据源访问警告 NU1900。`dotnet publish src/Services/ApiService/ApiService.csproj -c Release -r win-x64 --self-contained true --nologo -v:q` 通过，保留既有 HybridCache IL2026/IL3053/IL2104 警告；未运行该原生产物。
- 启动 AppHost（本机 Aspire + WSLc）后，`node scripts/TestFastApiAppHostSso.cjs` 通过：FastAPI 登录、授权回调、会话和受保护 API 成功，React 与 Angular 免重复登录。`node scripts/TestBffSso.cjs` 通过：ASP.NET BFF 首次登录后 FastAPI、React、Angular 复用 IAM 会话，两个 BFF 的 subject 一致、受保护 API 和本地退出通过；ASP.NET BFF 在 IAM 手动登记并单独启动。
- 管理后台实际显示 FastAPI 客户端；重启 ApiService 后客户端 ID 不变且无重复；错误客户端密钥返回 400 `OAuthInvalidClient`。未测试 IAM Native AOT 原生产物登录、生产 HTTPS 配置、刷新令牌和跨站注销广播。

- 2026-12-11：AppHost 通过 Aspire Python 集成注册 `FastApiSampleService`，独立 secret 参数注入客户端和会话密钥；缺少参数时 IAM 等其他资源仍可启动。`dotnet msbuild src/AppHost/AppHost.csproj /t:Compile`、`aspire start --non-interactive` 和 `aspire wait FastApiSampleService --status up --timeout 30 --non-interactive` 通过。本机安装 Python 3.13 后，HTTPS 首页返回 200，登录返回 302，回调为 `https://localhost:4301/auth/callback`。本次使用临时密钥，仅验证授权跳转，未用已登记客户端完成完整回调；用户需登记客户端并提供匹配的密钥。该示例不进入 IAM Native AOT 发布闭包。

- 根据四系统 SSO 测试结果精简 `usage.md`：仅保留三种接入方式的 AI 提示词；README 和第三方接入说明链接到相应示例。此次仅修改文档，不改变现有验证结果或 AOT 行为。

- 文档补充 BFF、FastAPI 和 SPA 的独立客户端登记、配置映射、启动与排障步骤，以及各自 AI 提示词；现有联调状态和 3/4 进度不变。本次仅文档更新，AOT 无运行时影响；`git diff --check` 与 README、usage、第三方接入及 FastAPI README 的 Markdown 本地链接检查通过，未运行服务或新增联调。

- ASP.NET Core：`src/Services/AspNetBffSampleService/` 使用官方 OIDC 中间件、独立机密客户端和 PKCE；令牌放在进程内服务端票据，固定下游 API，注销使用防伪 token。`IAM.slnx` 已加入项目。
- FastAPI：`src/Services/FastApiSampleService/` 使用 Authlib，显式配置 `client_secret_post`、S256 和服务端状态缓存；服务端保存 OAuth 令牌，注销使用 CSRF token。两个示例均提供注册与运行说明；密钥必须在环境中注入。
- 构建：`dotnet build src/Services/AspNetBffSampleService/AspNetBffSampleService.csproj --no-restore --nologo -v:q` 退出 0；存在 `NU1900`，此环境无法读取 NuGet 漏洞数据。
- AOT：`dotnet publish src/Services/AspNetBffSampleService/AspNetBffSampleService.csproj -c Release -r win-x64 --self-contained true --no-restore --nologo -v:q` 退出 0；保留 `NU1900`。发布的原生程序配置可写 Data Protection 目录后，首页返回 200，缺少 CSRF token 的注销返回 400。此前首轮 smoke 发现 AOT JSON 元数据缺失导致 500，加入 JSON 源生成后重测通过。
- FastAPI：使用隔离目录 `.artifacts/bff-python` 安装 `pyproject.toml` 所列依赖（Authlib 1.9.11）；Python TestClient 检查首页 200、匿名状态、受保护接口 401、错误 CSRF 403；使用模拟 Discovery 检查登录重定向、S256、state、nonce 和错误 state 拒绝。运行时出现 Authlib/httpx 与 Starlette TestClient 的弃用提示，未确认对后续版本的影响。
- 当时未覆盖真实 IAM 登录和两个示例之间的 SSO；后续验证见下文。两套内存存储仅供单实例演示，生产需具备安全的持久化/分布式会话和密钥管理。

### 2026-12-10：真实授权兼容修复

- 实际登录发现 ASP.NET Core 示例发送 `form_post` 和含双斜杠的回调；现已改用 `query` 并修正拼接，真实登录验证通过。禁用默认入站声明映射后，两个 BFF 的会话 `sub` 已验证一致。
- IAM 管理员令牌签发使用 `Authentication:Jwt:ValidIssuer`，AppHost 原先只注入了 `Authentication:Issuer`；现为 ApiService 单独注入相同签发者，避免将 JWT 配置传播到其他 API。重启后管理员登录及客户端登记通过。
- FastAPI 首次回调因 IAM JWKS 输出 `x5c`、`x5t` 为 null 而被 Authlib/joserfc 拒绝；现缺省时不输出，并修正 `x5t#S256` 字段名。`aspire resource ApiService rebuild --non-interactive` 构建 0 警告、0 错误；实际 JWKS 已由 joserfc 成功导入，FastAPI 回调和 API 调用通过。

### 2026-12-10：跨系统 SSO 与回归

- 本机通过 `ASPIRE_ENVIRONMENT=Testing`、`aspire start --non-interactive` 启动 AppHost（WSLc PostgreSQL/Redis），`aspire wait` 确认 IAM、示例 API、Angular、React 就绪；为两个 BFF 分别注册独立机密客户端。验证结束执行 `aspire stop --non-interactive`。
- 通过 `scripts/TestBffSso.cjs`，在同一全新浏览器上下文首先登录原生 ASP.NET BFF，再依次访问 FastAPI、React 和 Angular；后三个系统均未再次打开 IAM 登录页，首次授权确认按客户端独立处理。两种 BFF 的用户 `sub` 一致，受保护 API 返回 200，React 受保护 API 调用成功；两个 BFF 的退出流程通过。
- 附加检查：FastAPI 匿名受保护访问 401、无效 CSRF 403，错误客户端密钥被拒绝；FastAPI 的模拟 Discovery 测试覆盖了无效 state；早先 PT0005 已验证未注册回调被拒绝。BFF 浏览器存储中未发现令牌字段。
- `dotnet publish src/Services/AspNetBffSampleService/AspNetBffSampleService.csproj -c Release -r win-x64 --self-contained true --no-restore --nologo -v:q` 和 `dotnet publish src/Services/ApiService/ApiService.csproj -c Release -r win-x64 --self-contained true --nologo -v:q` 均退出 0。IAM 保留既有 HybridCache `IL2026`、`IL3053`、`IL2104` 警告；BFF 的沙箱构建存在 NuGet 漏洞源访问警告 `NU1900`。
- 未覆盖：IAM 原生 AOT 产物的登录和 JWKS 实际运行、FastAPI 使用 HTTPS 生产部署、过期/刷新令牌、全局注销广播及撤销后即时失效；上述不影响本次已通过的跨系统登录验证，但不得视为生产能力已验证。

## 复现跨系统 SSO 测试

1. 按 [ASP.NET Core 示例](../../../src/Services/AspNetBffSampleService/README.md)登记其客户端及密钥。FastAPI 客户端由 AppHost 开发环境自动登记；已有客户端不会被覆盖，配置需参考 [FastAPI 示例](../../../src/Services/FastApiSampleService/README.md)。
2. 启动 Aspire，并等待 IAM、FastAPI、React API、Angular 和 React 示例就绪；按示例说明单独启动 ASP.NET Core BFF（`https://localhost:9040`）。安装 `src/ClientApp/WebApp` 的依赖，并准备 Microsoft Edge。
3. 在仓库根目录执行，账号应是测试账号：

   ```powershell
   $env:E2E_USER_EMAIL = '<测试账号邮箱>'
   $env:E2E_USER_PASSWORD = '<测试账号密码>'
   node scripts/TestBffSso.cjs
   ```

脚本使用固定本地示例地址，并允许浏览器忽略本地证书错误；它不会创建客户端或启动服务。实际后端仍须信任 IAM 和 API 的证书，生产环境不得依赖浏览器忽略证书错误。
