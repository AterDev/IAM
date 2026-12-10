# 如何接入 IAM

要求用户提供IAM地址，如 https://iam.xxx.com ，并准备以下信息；未知项保留为待确认，不要把示例值当作已注册的配置：

| 参数 | 说明 |
|---|---|
| IAM Issuer / Authority | 例如 `https://iam.xxx.com`；发现地址为其后的 `/.well-known/openid-configuration` |
| Client ID | 为接入应用在 IAM 注册的唯一标识 |
| Redirect URI | 登录回调的完整地址，必须与 IAM 注册值精确一致 |
| Post-logout Redirect URI | 如使用 IAM 登出，提供并登记精确的登出回调地址 |
| Scope / API Resource | 至少 `openid`，按需申请 `profile`、`email` 及业务 API scope；API audience 与 IAM 资源配置一致 |
| Client secret | 仅服务端机密客户端需要；通过密钥管理或环境变量提供，禁止提交仓库 |
| 允许的来源 | 浏览器直接跨源访问 IAM 或 API 时，分别在对应服务配置允许的前端 origin；它与回调 URI 是不同配置 |

每个应用独立注册客户端。已有 IAM 会话可减少重复输入密码，但每个应用仍要完成自己的授权流程；不共享其他应用的令牌。首次授权可能需要用户确认。

## 选择接入方式

| 方式 | 适用项目 | OIDC 客户端及令牌位置 | 仓库示例 |
|---|---|---|---|
| 前后端分离 + BFF | Vue 3、Angular 或 React，项目有可承担 BFF 职责的后端；推荐用于新项目 | 机密客户端在服务端，令牌保存在服务端；浏览器通过安全会话调用 BFF | [ASP.NET Core BFF](src/Services/AspNetBffSampleService/README.md) |
| FastAPI + Jinja2 | 服务端渲染页面，登录回调和会话由 FastAPI 处理 | 机密客户端和令牌在服务端；浏览器持有会话 Cookie | [FastAPI + Jinja2](src/Services/FastApiSampleService/README.md) |
| 浏览器直接接入 | 没有可用后端，或现有应用暂时不能采用 BFF | Public SPA 客户端；浏览器处理授权码及令牌，不保存 client secret | [Angular/React 跨站示例](docs/Development/V1/ReactAspNetSso示例接入与验证.md) |

以上三种方式使用同一个 IAM Issuer，但必须分别登记客户端和精确回调。仓库现有 Angular、React 示例属于浏览器直接接入，不是 BFF；已验证两个服务端示例与 Angular、React 的同浏览器 SSO 和受保护 API 调用，详见 [PT0006](docs/Development/V1/PT0006-BffSamples.md)。以下地址均是示例，替换时包括协议、端口和路径一起核对。

目前 Aspire AppHost 没有编排这两个服务端示例；启动 IAM 和示例 API 后，需按各自说明另外启动 BFF 与 FastAPI。两个示例不会自动创建机密客户端，也不提供默认 client secret。

## 一次性准备：在 IAM 中登记客户端和资源

1. 确认 IAM 的对外 HTTPS 地址，例如 `https://iam.xxx.com`；访问 `https://iam.xxx.com/.well-known/openid-configuration`，确认返回的 `issuer` 与接入应用使用的 Authority、令牌的 `iss` 一致。
2. 以管理员身份在 IAM 登记**每个应用自己的客户端**。BFF 和 FastAPI 使用 `Confidential` / `Web`；纯浏览器应用使用 `Public` / `Spa`。启用 PKCE，登记实际登录回调和需要的登出回调，授予 `openid` 及业务需要的 scope。
3. 需要调用受保护 API 时，在 IAM 中确认该 API 的 scope 和 API resource，关联到对应客户端；接入 API 单独配置相同的资源 audience 并校验所需 scope。示例中的 `ReactSampleAPI` 是开发环境示例资源，并非其他环境自动存在。
4. 机密客户端的 Client ID 和创建时返回的 secret 分别配置到该应用服务端；secret 遗失时使用 IAM 的密钥轮换功能并同步服务端配置。浏览器应用不使用或保存 secret。客户端登记、回调修改和密钥管理应由 IAM 管理员完成，不能仅靠设置地址自动完成。
5. 浏览器脚本直接跨源访问 IAM 或 API 时，在**对应服务**配置精确的允许 origin；仅靠浏览器顶层跳转登录不需要为该跳转设置 CORS。回调 URI 是完整地址，CORS origin 不包含路径，两者不能互换。

本仓库两个服务端示例默认登记值如下；机密客户端不会由 IAM 自动创建：

| 配置 | ASP.NET Core BFF | FastAPI + Jinja2 |
|---|---|---|
| Client ID | `AspNetBffSampleClient` | `FastApiBffSampleClient` |
| 客户端类型 | `Confidential` / `Web` | `Confidential` / `Web` |
| 登录回调 | `https://localhost:9040/signin-oidc` | `http://localhost:4301/auth/callback` |
| 登出回调 | `https://localhost:9040/` | `http://localhost:4301/` |
| Scope | `openid profile email ReactSampleAPI` | `openid profile email ReactSampleAPI` |
| API resource | `ReactSampleAPI` | `ReactSampleAPI` |

## 前后端分离 + BFF：配置与对接

1. 在 IAM 为 BFF 登记 `Confidential` / `Web` 客户端，关联目标 API scope/resource。前端的登录按钮访问同源 BFF 的登录路由；BFF 跳转 IAM、接收回调并建立本地会话。前端启动时调用 BFF 的会话接口读取登录状态；已有登录页面保留原登录并增加 SSO 入口。
2. **前端**配置自身的 BFF 地址和（如界面需要展示）公开 IAM 地址；不接收 secret 或令牌。**BFF**配置 IAM Authority、Client ID、secret、回调、scope 和下游 API 地址；**API**单独配置 IAM Authority、预期 audience 和 scope，验证 Access Token 签名及声明。
3. 以本仓库 ASP.NET Core 示例为例，从仓库根目录进入 `src/Services/AspNetBffSampleService`，完成上表客户端登记后执行：

   ```powershell
   $env:Authentication__Issuer = 'https://localhost:9900'
   $env:Authentication__ClientId = 'AspNetBffSampleClient'
   $env:Authentication__ClientSecret = '<IAM 返回的 secret>'
   $env:Authentication__Scope = 'openid profile email ReactSampleAPI'
   $env:Bff__PublicOrigin = 'https://localhost:9040'
   $env:Bff__DownstreamApi = 'https://localhost:9002/api/protected'
   dotnet run --project .\AspNetBffSampleService.csproj --urls https://localhost:9040
   ```

   打开 `https://localhost:9040/`，经登录后在页面访问 `/api/downstream`。示例将 `/signin-oidc` 拼接到 `Bff:PublicOrigin` 作为登录回调，`/` 作为登出返回地址；它们必须与 IAM 登记值一致。设置本地 HTTPS 开发证书并启动 IAM 和受保护 API。生产部署应提供安全共享的服务端会话及 Data Protection 密钥，详见[示例说明](src/Services/AspNetBffSampleService/README.md)。
4. 对其他后端技术栈使用其成熟 OIDC 库与同样的注册参数；为当前 IAM 的 token 端点配置并实际验证 `client_secret_post`。不要把 BFF 的 token 或 secret 输出到前端或日志。

## FastAPI + Jinja2：配置与对接

在 IAM 登记上表的 FastAPI 机密客户端。进入 `src/Services/FastApiSampleService` 并按[示例说明](src/Services/FastApiSampleService/README.md)创建虚拟环境、安装依赖；运行前至少配置下列环境变量：

```powershell
$env:IAM_ISSUER = 'https://localhost:9900'
$env:IAM_CLIENT_ID = 'FastApiBffSampleClient'
$env:IAM_CLIENT_SECRET = '<IAM 返回的 secret>'
$env:IAM_SCOPE = 'openid profile email ReactSampleAPI'
$env:APP_ORIGIN = 'http://localhost:4301'
$env:IAM_POST_LOGOUT_REDIRECT_URI = 'http://localhost:4301/'
$env:API_URL = 'https://localhost:9002'
$env:SESSION_SECRET = '<随机生成的会话签名密钥>'
& .\.venv\Scripts\python -m uvicorn app:app --host 127.0.0.1 --port 4301
```

打开 `http://localhost:4301/`，使用登录入口；服务端接收 `APP_ORIGIN + /auth/callback` 并通过 `/api/protected` 转发受保护 API 请求。`.env.example` 是配置参考，程序**不会自动加载**它；调用示例 API 时应如上显式配置 scope。`API_URL` 是 API 的根地址，示例自行追加 `/api/protected`；ASP.NET Core 的 `Bff:DownstreamApi` 则是完整端点地址。生产环境使用 HTTPS、设置 `COOKIE_SECURE=true` 和 `API_VERIFY_TLS=true`，并使用安全的服务端会话存储；本地自签名 API 测试如需暂时设置 `API_VERIFY_TLS=false`，只限开发环境。

FastAPI 示例默认仅注销本地会话，设置 `IAM_GLOBAL_LOGOUT=true` 才进一步跳转 IAM；ASP.NET Core 示例的退出流程会同时发起 IAM 登出。两者都不保证其他站点已经持有的令牌立即失效。

## 浏览器直接接入：配置与对接

在 IAM 登记 `Public` / `Spa` 客户端并启用 PKCE S256；前端配置 `authority`、独立 `client_id`、完整 `redirect_uri`、`response_type=code` 和获准 scope，不配置 secret。登录后由浏览器持有 Access Token 调用 API；API 必须独立配置 IAM Authority、audience 和 scope 并验证令牌。浏览器应对 IAM 和 API 分别满足 CORS 要求，且必须评估 XSS、令牌存储与身份令牌验证能力。

仓库 React 示例使用 `VITE_IAM_AUTHORITY`、`VITE_API_URL` 和 `VITE_CLIENT_ID`；实际回调为当前浏览器 origin 下的 `/auth/callback`。Angular 示例的 Authority 和 API 地址见其 `environment` 配置，OIDC 参数见 `app.config.ts`。它们的注册值、运行步骤及验证范围见[跨站 SSO 文档](docs/Development/V1/ReactAspNetSso示例接入与验证.md)。当前 React 示例的 `oidc-client-ts` 3.3.0 有下述 ID Token 校验限制，不能因为示例登录成功便直接作为生产安全基线。

Angular 示例目前配置了刷新令牌和浏览器 localStorage；这是已有示例的实际配置，并非生产默认建议。刷新令牌轮换、重放检测和浏览器存储风险需要在目标环境单独验证。

## 对接检查与排障

1. 确认 IAM Discovery 可通过客户端使用的 HTTPS 地址访问，且 `issuer` 与配置及签发令牌一致；服务器端还要信任 IAM TLS 证书。
2. 发起登录，检查客户端 ID、PKCE S256、scope 和精确回调；按需在 IAM 完成该客户端的首次授权。成功回调后检查应用本地会话。
3. 调用受保护 API：BFF 方式由服务端携带 Access Token；浏览器直连方式由前端携带。检查 API 的 Authority、签名、audience、scope 和有效期。机密客户端 token 交换失败时先核对 secret 与 `client_secret_post`。
4. 分别验证匿名访问、错误回调或 state、错误密钥、错误 audience、缺少 scope、过期令牌和登出；有第二个应用时验证同一浏览器的 IAM SSO 会话复用。将未运行的项目明确记录为未验证。

| 现象 | 优先检查 |
|---|---|
| Discovery 或令牌的 issuer 不匹配 | `Authentication:Issuer`、反向代理的对外 HTTPS 地址和客户端 Authority；不要通过关闭校验绕过。 |
| 回调被拒绝 | 登记值是否与协议、主机、端口、路径及尾部斜杠完全一致。 |
| token 请求失败 | 客户端是否已批准、secret 是否正确，机密客户端是否使用 `client_secret_post`，PKCE verifier 是否随授权码提交。 |
| API 返回 401 / 403 | 分别检查令牌有效性和 audience、scope 授权，以及客户端关联的 API resource。 |
| 浏览器报告跨源错误 | 检查实际被浏览器直接访问的 IAM 或 API 的 `Cors:AllowedOrigins`；BFF 到 API 的服务端请求不受浏览器 CORS 限制。 |
| 注销后另一应用仍登录 | 本地会话、IAM 会话和其他应用已持有的令牌彼此独立；当前不保证跨站广播或令牌立即失效。 |

仓库提供 [四系统 SSO 验证脚本](scripts/TestBffSso.cjs)。先按上文启动 Aspire、完成两个 BFF 客户端登记并分别启动服务；安装 `src/ClientApp/WebApp` 的依赖，并确保本机有 Microsoft Edge。然后从仓库根目录设置测试账号并运行：

```powershell
$env:E2E_USER_EMAIL = '<测试账号邮箱>'
$env:E2E_USER_PASSWORD = '<测试账号密码>'
node scripts/TestBffSso.cjs
```

脚本在全新浏览器上下文先登录 ASP.NET BFF，随后检查 FastAPI、React、Angular 不再要求输入密码，并验证 BFF 会话身份、受保护 API 和本地退出。它使用固定本地示例地址且允许浏览器忽略本地证书错误，仅用于受控开发测试；脚本不自动登记客户端或启动服务，也不代表生产证书验证可以关闭。

## 推荐的接入类库

IAM 登录使用 OpenID Connect（OIDC）建立用户身份，并通过 OAuth 2.0 获取 API 访问令牌。依据 [RFC 9700](https://www.rfc-editor.org/rfc/rfc9700.html) 和 [RFC 10017](https://www.rfc-editor.org/rfc/rfc10017.html)，有后端的 Vue、Angular、React 应用优先采用 BFF：后端作为机密 OIDC 客户端完成登录并保管令牌，前端通过安全会话调用同源 BFF。前端使用各自框架的路由及 HTTP 客户端，无需引入浏览器 OIDC 库。BFF 降低令牌被浏览器脚本窃取的风险，但仍需防范 XSS 和 CSRF。

| 项目 | 推荐类库 | 适用方式 |
|---|---|---|
| Vue 3、Angular、React + Python BFF | [`Authlib`](https://docs.authlib.org/en/stable/oauth2/client/web/index.html) Starlette/FastAPI 集成 | OIDC 在 BFF 执行；前端通过项目现有 HTTP 客户端访问 BFF。 |
| Vue 3、Angular、React + Node.js BFF | [`openid-client`](https://github.com/panva/openid-client) | 在服务端使用通用 OIDC 客户端；按项目框架集成服务端会话。 |
| Vue 3、Angular、React + ASP.NET Core BFF | [ASP.NET Core OpenID Connect](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-oidc-web-authentication?view=aspnetcore-10.0) | 使用官方 OIDC 与 Cookie 认证；令牌放在服务端安全存储。 |
| Vue 3、Angular、React + Spring BFF | [Spring Security OAuth2 Login](https://docs.spring.io/spring-security/reference/servlet/oauth2/login/index.html) | 使用官方 OIDC 登录与服务端会话。 |
| FastAPI + Jinja2 | [`Authlib`](https://docs.authlib.org/en/stable/oauth2/client/web/index.html) 的 Starlette/FastAPI 集成 | 服务端发起授权、处理回调并换取令牌。 |
| Angular 纯浏览器应用 | [`angular-auth-oidc-client`](https://github.com/damienbod/angular-auth-oidc-client) | 有明确理由不能使用 BFF 时的候选；选择兼容版本并完整验证安全及 IAM 互通性。 |

现阶段不为 Vue 或 React 纯浏览器应用指定已验证的安全默认库：`oidc-client-ts` 3.3.0 存在下述校验缺口，其 React 封装同样受影响；如不能使用 BFF，须另行选择并验证满足下列安全要求的通用 OIDC 库。已有类库只有经版本、维护及安全能力核实后才可复用。安装前检查版本兼容性、许可证和安全维护状态；ASP.NET Core 与 Authlib 已完成本地 IAM 基本联调，其他服务端库尚未联调。

**安全基线：** 使用 Authorization Code + PKCE S256、精确回调、TLS、state 和 nonce；不要使用 Implicit、Password Grant 或在 URL 中传递 Access Token。OIDC 客户端应校验 ID Token 的 issuer、audience、有效期、nonce 和必要签名；API 独立校验 Access Token。BFF 的 session cookie 应设置 `Secure`、`HttpOnly` 和适当 `SameSite`，并对状态变更请求实施 CSRF 防护；会话和令牌存储于服务端，包含过期与失效机制。Starlette 默认 `SessionMiddleware` 的 Cookie 签名但可读取，不能存放令牌或 client secret。浏览器应用如需刷新令牌，应先确认 IAM 的轮换及重放检测或发送方约束满足 RFC 9700；当前仓库未完成这方面验证，不要默认启用。

## 与当前 IAM 的兼容性与配置

仓库现提供 [ASP.NET Core BFF 示例](src/Services/AspNetBffSampleService/README.md) 和 [FastAPI + Jinja2 示例](src/Services/FastApiSampleService/README.md)。它们需要分别登记机密客户端并按说明配置密钥，验证范围以各示例及 PT 的实际记录为准。

以下结论基于当前仓库实现及已有示例，不代表对所有类库版本和生产部署的认证或完整兼容性测试。IAM 的 Discovery 提供授权码、S256、RS256 和 JWKS；接入时 Authority 应与 Discovery 中的 `issuer` 和实际签发的 `iss` 一致。设置 `Authentication:Issuer` 时避免尾部斜杠，以免 Discovery 规范化地址与令牌中的 issuer 不一致；生产环境使用 HTTPS。

| 类库 / 场景 | 当前证据与注意事项 |
|---|---|
| Angular `angular-auth-oidc-client` | 仓库 Angular 示例使用 22.0.3，已有登录和受保护 API 的端到端验证。配置 `authority`、`clientId`、`redirectUrl`、`responseType: 'code'` 和已授权 scope；保持 issuer 和 ID Token 校验开启。刷新及完整失败路径仍需在目标部署验证。 |
| Vue `oidc-client-ts` | 与 React 示例使用相同底层库的授权码流程，但本仓库没有 Vue 接入验证；需自行验证 Vue 路由、回调与部署配置。必须处理下文所述 ID Token 校验限制。 |
| React `oidc-client-ts` | 仓库 React 示例使用 3.3.0，已有登录及 API 调用验证；这不等于 ID Token 安全校验已通过。必须处理下文所述限制。 |
| React `react-oidc-context` | 基于 `oidc-client-ts`，本仓库没有单独验证此封装；同样受所选底层版本的限制影响，须验证回调处理及清除 URL 参数。 |
| 服务端 OIDC 库 | Authlib 与 ASP.NET Core OIDC 已完成本地 IAM 登录、SSO 和 API 调用；`openid-client`、Spring Security 尚未联调。当前 token 端点要求机密客户端通过表单提交凭据，需配置或验证 `client_secret_post`。 |

**令牌端点认证差异：** 当前 Discovery 声明 `client_secret_basic` 和 `client_secret_post`，但 `/connect/token` 只从表单读取 `client_id` / `client_secret`，不解析 HTTP Basic。Authlib 的机密客户端需在注册时明确配置 `token_endpoint_auth_method='client_secret_post'`，例如放入 `client_kwargs`；同时配置 `code_challenge_method='S256'` 和 `scope='openid profile email'`。不要在 SPA 中使用密钥：Public SPA 通过表单发送 `client_id`，无需客户端认证；Discovery 当前未列出 `none`，严格依赖该元数据的客户端需要实际验证。此差异应由 IAM 后续修正，不能因元数据声明而假设 Basic 可用。

**`oidc-client-ts` 安全边界：** 仓库所用 [3.3.0 的响应校验源码](https://github.com/authts/oidc-client-ts/blob/v3.3.0/src/ResponseValidator.ts) 解码 ID Token 并检查 `sub`，但该校验路径未检查 `iss`、`aud`、`exp` 或签名，也没有对应的 nonce 检查；上游关于声明校验的[问题报告](https://github.com/authts/oidc-client-ts/issues/2475)仍需结合所选版本核实。`react-oidc-context` 不会独立补齐底层校验。不能仅因示例登录成功就认定 ID Token 校验完整；选用已验证满足要求的版本或成熟组件，或通过服务端/BFF 完成身份令牌验证，确认 issuer、audience、有效期、nonce 及所需签名校验后再用于身份决策。不要自行编写 JWT 密码学验证代码。API 仍须独立验证 Access Token。

**会话、刷新与登出：** 当前授权端点未实现 `prompt=none` 等语义，不要依赖 iframe 静默登录或会话监控；优先关闭这些功能，刷新令牌方案也须先验证注册、续期和失败处理。IAM 当前即使未申请 `offline_access` 也可能签发刷新令牌，应按实际响应与风险处理。登出回调须精确登记，当前登出实现不验证 `id_token_hint`，不能视为完整的 RP-Initiated Logout 或跨站令牌即时失效。

**联调检查：** 先检查部署的 Discovery、JWKS、浏览器到 IAM 的 CORS 和 TLS，再用独立客户端验证登录、一次性授权码、错误回调、PKCE、令牌交换与 API 的 issuer/audience/scope 校验。FastAPI 同时验证错误 secret、`client_secret_post`、state/nonce 和服务器端会话。Vue 集成与 React 封装尚未运行端到端测试，其他未覆盖项见 PT。

## AI 提示词：前后端分离 + BFF

```text
请检查当前项目，为现有前端和后端接入已部署的 IAM SSO，完成代码、配置、必要测试和接入说明。先识别项目实际使用 Vue 3、Angular 或 React、后端技术栈、现有登录和授权机制，遵循项目现有约定，不要假设目录或框架。

类库选择：优先使用 BFF，Vue 3、Angular、React 使用项目自身路由和 HTTP 客户端；Python BFF 使用 Authlib，Node.js BFF 使用 openid-client，ASP.NET Core BFF 使用官方 OpenID Connect，Spring BFF 使用 Spring Security OAuth2 Login。仅在版本、安全能力和 IAM 兼容性核实后复用已有库；遵循 RFC 9700、RFC 10017 和各库官方文档，不要手写 OAuth/OIDC 协议流程。

兼容限制：当前 IAM 的 token 端点只从表单读取客户端凭据，显式使用 client_secret_post，不要假定 Discovery 声明的 client_secret_basic 可用；不要假设登录成功即完成身份校验。默认不要依赖 prompt=none、iframe 静默登录或跨站即时注销。

IAM Issuer/Authority： https://iam.xxx.com
Client ID：<IAM 中注册的本应用服务端 client ID>
Client secret：<由服务端部署环境安全注入>
登录回调 URI：<本应用 BFF 完整回调地址>
登出回调 URI：<已注册的完整地址，若需要>
API resource/audience：<实际注册值>
Scope：openid profile email <实际获准的 API scope>

要求：
1. 前端提供按环境配置的 IAM 公开地址及 BFF 地址，并通过本项目登录入口发起跳转；不要暴露 client secret 或令牌。BFF 单独配置 IAM Authority、client ID、secret、回调 URI 和 scope，通过 OIDC Discovery 使用机密客户端与 Authorization Code + PKCE（S256），验证 state、nonce 和 ID Token。保持回调 URI 与 IAM 登记值完全一致，并显式使用 client_secret_post。
2. 若已有登录页面，保留现有登录并增加“SSO 登录”按钮；没有登录页面时，新增登录页面和 SSO 登录入口，点击后通过浏览器顶层跳转到 IAM。实现回调、登录状态和安全的返回地址处理；授权拒绝、回调错误及网络失败应显示可恢复的错误。不要复制或收集 IAM 密码。
3. BFF 在服务端持有 Access Token 并调用需要保护的后端 API；浏览器使用安全会话调用 BFF，不接收令牌。受保护 API 必须单独通过环境配置 IAM Authority/Issuer、API audience 和必要 scope，按 Discovery/JWKS 验证 Access Token 的签名、issuer、audience 和有效期，并执行适用的授权检查。不要把 ID Token 当作 API Access Token，也不要仅解析 JWT 而不验证。保留既有登录及授权方式，明确需要受保护的路由。
4. BFF 使用服务端会话与令牌存储，Cookie 设置 Secure、HttpOnly 和合适的 SameSite，对状态变更请求提供 CSRF 防护，并处理会话过期与注销。明确需要跨源请求时各服务允许的精确 CORS origin；不要把回调 URI 当作 CORS origin。评估 XSS、令牌存储及刷新风险，不默认启用尚未验证的刷新策略。
5. 列出需要 IAM 管理员登记的独立机密客户端、PKCE、精确登录与登出回调、scope、API resource 及 CORS 配置；不要声称仅设置地址即可完成注册。提供不含真实密钥的环境配置示例。
6. 验证登录跳转与回调、已有登录入口、有效 token 调用、匿名/无效/过期 token、错误 audience 或缺少 scope、回调错误和 CORS；条件允许时验证同一浏览器已有 IAM 会话的 SSO。说明实际执行结果、无法执行的步骤和人工配置项。若支持注销，区分本地注销与 IAM 注销；不要假定其他应用令牌即时失效或存在跨站注销广播。

缺少真实 Client ID、回调、API resource 或凭据时，先完成不依赖这些值的实现，以清晰占位配置报告待补内容，不要猜测已注册的值或伪造端到端验证结果。

若项目确实无法采用 BFF，明确说明原因和风险，使用已验证安全属性的浏览器 OIDC 客户端及独立 Public SPA 注册，不使用 client secret；Angular 可评估 angular-auth-oidc-client。Vue、React 不默认采用 oidc-client-ts 3.3.0，除非安全缺口已得到可信修复并验证。浏览器令牌、刷新机制和 XSS 风险须单独评估，不默认启用刷新令牌。
```

## AI 提示词：浏览器直接接入

```text
请检查当前 Vue 3、Angular 或 React 项目及其受保护 API，为现有系统接入 IAM SSO。先识别现有登录流程与项目约定。此项目采用浏览器直接接入，请说明该选择的令牌存储及 XSS 风险，不要把客户端密钥放入浏览器。

IAM Authority：https://iam.xxx.com
SPA Client ID：<IAM 已登记的 Public / Spa client ID>
登录回调 URI：<IAM 已登记的完整地址>
登出回调 URI：<IAM 已登记的完整地址>
Scope：openid profile email <获准的业务 API scope>
API 地址及 audience：<实际值>

要求：选择并验证适合现有框架及版本的成熟通用 OIDC 库，通过 Discovery 使用 Authorization Code + PKCE S256；核实 state、nonce、ID Token issuer、audience 和有效期等校验，并遵循该库对签名验证的安全要求。不要默认将 oidc-client-ts 3.3.0 作为满足完整 ID Token 校验的方案。已有登录页面增加 SSO 按钮，没有登录页面则新建页面；处理授权回调和失败提示。前端按环境配置 IAM Authority、client ID、回调和 API 地址；API 独立配置 IAM Authority、audience、scope、JWKS 签名和有效期校验。分别配置浏览器访问 IAM 与 API 的精确 CORS origin；不共享其他应用的令牌，不默认启用尚未验证的刷新或 iframe 静默登录。列出 IAM 客户端登记事项，验证正常登录、错误回调、state、无效/过期令牌、错误 audience、缺少 scope 和 CORS；如缺少凭据或部署条件，以占位配置和未运行记录说明，不伪造验证结果。
```

## AI 提示词：FastAPI + Jinja2

```text
请检查当前 FastAPI + Jinja2 项目，为其接入已部署的 IAM SSO，完成代码、配置、必要测试和接入说明。先识别现有路由、模板、会话、登录和授权机制，沿用项目约定并保持现有登录可用。

类库选择：推荐 Authlib 的 Starlette/FastAPI OAuth 客户端集成；如已有成熟兼容的 OIDC 库则优先复用。选择兼容的稳定版本，按官方文档配置并验证，不要手写 OAuth/OIDC 协议流程。注意 Starlette 默认签名会话 Cookie 可被客户端读取，令牌和密钥必须留在服务端。

兼容限制：当前 IAM 的 token 端点不解析 HTTP Basic，Authlib 明确使用 token_endpoint_auth_method='client_secret_post'，并配置 code_challenge_method='S256'；不要仅根据 Discovery 宣称的 Basic 支持进行配置。验证 state、nonce、授权码交换与 ID Token 校验。

IAM Issuer/Authority： https://iam.xxx.com
Client ID：<IAM 中注册的本应用服务端 client ID>
Client secret：<由部署环境安全注入，绝不写入代码或模板>
登录回调 URI：<本应用服务端完整回调地址>
登出回调 URI：<已注册的完整地址，若需要>
Scope：openid profile email <实际获准的 scope>
API resource/audience：<若本项目提供 Bearer API，填写实际注册值>

要求：
1. 服务端以可配置 IAM Authority、client ID、client secret、回调 URI 和 scope 的方式接入。使用适用于 FastAPI 的成熟 OIDC 库和 Discovery，采用 Authorization Code 流程与 PKCE S256；针对当前 IAM 配置 client_secret_post，并确认机密客户端已正确注册。验证 state、nonce、ID Token 签名、issuer、audience 和有效期，授权码交换和密钥均留在服务端。
2. 若已有登录页面，保留原有登录并增加“SSO 登录”按钮；没有登录页面时，新增 Jinja2 登录页面及按钮。按钮进入本项目登录路由，由服务端发起到 IAM 授权端点的浏览器顶层跳转；回调成功后建立本项目会话，失败或用户拒绝时显示可恢复的错误。限制登录后返回地址，避免开放重定向。
3. 前端模板提供明确的 IAM 接入配置：服务端从同一个环境配置读取 IAM Authority，并按需作为公开配置传给模板，或由模板使用同源登录路由间接发起 IAM 登录；不得暴露 client secret、令牌或内部配置。后端必须独立读取并使用该 Authority。不要为了满足前端配置而在浏览器发起令牌交换。
4. 使用安全的服务端会话和受保护的 Cookie，按实际部署启用 Secure、HttpOnly、适当的 SameSite 和 CSRF 防护；不要把令牌或密钥放入浏览器可读的会话 Cookie。若项目还暴露 Bearer API，独立配置 API audience/scope，并验证 Access Token 的签名、issuer、audience 和有效期；不要把 ID Token 当作 API Access Token。
5. 列出需要 IAM 管理员登记的服务端客户端、认证方式、精确登录和登出回调、scope 和所需 API resource。仅当浏览器确实跨源调用 IAM 或 API 时，分别配置对应服务的精确 CORS origin；浏览器重定向本身不等于跨源脚本调用。提供不含真实密钥的环境配置示例。
6. 验证登录入口、重定向、回调、会话与既有登录、授权拒绝和错误回调；如存在 Bearer API，验证匿名、无效、过期、错误 audience 和缺少 scope。条件允许时验证 IAM 已有会话的 SSO。报告实际结果、未运行验证和人工配置项；区分本地及 IAM 注销，不假定跨站即时注销。

缺少真实 Client ID、secret、回调或资源配置时，先完成不依赖这些值的实现，以清晰占位配置报告待补内容，不要猜测已注册的值或伪造端到端验证结果。
```
