# IAM 单点登录接入提示词

先按第 1 章在 IAM 管理后台登记应用。前后端分离项目继续阅读第 2、3 章，FastAPI 服务端渲染项目跳到第 4 章。登录后解析令牌、读取用户资料和获取应用权限见第 5 章。以下示例使用独立域名，接入时按实际环境替换。

## 1. IAM 管理后台配置

### 准备作用域和 API 资源

1. 打开 **作用域管理**，确认已有 `openid`、`profile`，需要邮箱时再检查 `email`。调用业务 API 时，查找或添加作用域，填写作用域名称 `sample_api`、显示名称“示例 API 访问权限”。
2. 打开 **资源管理**，查找或添加目标 API，填写资源名称 `sample_api`、显示名称“示例 API”。只使用 FastAPI 本地会话且不调用业务 API 时，可跳过业务作用域和资源配置。
3. 打开 **应用管理 → 添加应用**，按下表登记。已存在的应用可直接编辑。**作用域和可访问资源要在应用里分别选择**，即使二者同名也要分别保存。配置和代码使用名称，显示名称仅方便识别。

### 登记应用

每个独立部署的应用使用自己的客户端 ID。SPA 一列以 React 为例，Angular 和 Vue 3 按各自部署地址登记。下列 ID 是新建示例，使用现有应用时以后台记录为准。

| 后台字段 | SPA 调用业务 API | FastAPI + Jinja2 仅登录 |
| --- | --- | --- |
| 应用类型 | 单页应用（公共客户端） | Web 应用（机密客户端），不要选服务间调用 |
| 客户端 ID | `react_spa` | `fastapi_web` |
| 客户端密钥 | 不使用 | 创建后复制并安全保存，仅交给服务端 |
| 重定向 URI | `https://app.xxx.com/auth/callback` | `https://web.xxx.com/auth/callback` |
| 登出后重定向 URI | `https://app.xxx.com/logged-out` | `https://web.xxx.com/?logged_out=1` |
| 后台退出通知 URI | 留空 | `https://web.xxx.com/backchannel-logout`，须允许 IAM 服务器访问 |
| 作用域 | 勾选 `openid`、`profile`、`sample_api` | 勾选 `openid`、`profile`，请求邮箱时另选 `email` |
| 可访问资源 | 选择资源名称为 `sample_api` 的条目 | 留空，若调用业务 API，再添加对应资源和作用域 |

这两种应用均使用授权码和 PKCE S256。保存后打开应用详情，核对上述选项和完整 URI，包括协议、域名、端口、路径、尾斜杠及查询参数。新应用默认继承全局授权策略。仅对受信任的自有应用预授权所需范围。需要用户确认时，首次授权应允许用户交互。

### 将后台配置填入项目

| 配置来源 | SPA / FastAPI 参数 | API 或令牌中的对应值 |
| --- | --- | --- |
| IAM 公开地址 `https://iam.xxx.com` | SPA 的 `authority`、FastAPI 的 `IAM_ISSUER` | API 的 `Authentication:Issuer`，须与发现文档的 `issuer` 和令牌的 `iss` 一致 |
| 应用 → 客户端 ID | React、Vue 3 的 `client_id`，Angular 的 `clientId`，FastAPI 的 `IAM_CLIENT_ID` | 标识发起登录的应用，不填入 API 的 `Audience` |
| 应用 → 作用域 | SPA 的 `scope`、FastAPI 的 `IAM_SCOPE`，多个名称用空格分隔 | API 策略检查访问令牌的 `scope` 是否包含业务作用域 |
| 应用 → 可访问资源 → 资源名称 | 在后台授权给应用，前端无需把资源名称填作客户端 ID | IAM 将资源名称写入访问令牌的 `aud`，API 的 `Authentication:Audience` 填目标资源名称 |
| 应用 → 重定向 URI 的来源 | 示例 SPA 来源为 `https://app.xxx.com` | API 的 `Cors:Origin` 只填来源，不含回调路径。业务 API 地址另配为 `https://api.xxx.com` |

**联调排查**：若授权返回 `invalid_scope`，核对请求的每个作用域是否已分配给该应用。若登录成功但 API 报受众校验失败，核对“可访问资源”和 `Authentication:Audience`。若身份有效但接口返回 403，检查令牌中的业务作用域和接口权限。修改授权后重新获取访问令牌再验证。

## 2. ASP.NET Core API

### 配置认证与授权

- 安装与目标框架匹配的 `Microsoft.AspNetCore.Authentication.JwtBearer`。在 `appsettings.json` 中加入以下配置。

```json
{
  "Authentication": {
    "Issuer": "https://iam.xxx.com",
    "Audience": "sample_api"
  },
  "Cors": {
    "Origin": "https://app.xxx.com"
  }
}
```

- `Program.cs` 注册 `AddControllers()`。用 `AddCors` 配置默认策略，仅允许上述前端来源、所需 HTTP 方法以及 Authorization、Content-Type 请求头。
- 用 `AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(...)` 注册认证。将 Authority 设为 Issuer，Audience 设为 API 受众，保留 HTTPS 元数据校验并使用 ASP.NET Core JwtBearer 的默认声明映射。默认映射会把 JWT 的 `roles` 映射为 `ClaimTypes.Role`，因此业务代码可直接使用 `User.IsInRole(...)`、`policy.RequireRole(...)`，或读取 `User.FindAll(ClaimTypes.Role)`。通过发现文档和 JWKS 验签，校验 iss、aud 和有效期。
- 在 `OnTokenValidated` 中用命名 HttpClient 携带原 Authorization 头请求 `GET https://iam.xxx.com/connect/session-status`。禁用自动重定向与 Cookie，超时 5 秒。仅 200 放行，其他状态或请求失败调用 `context.Fail(...)`。
- 用 `AddAuthorization` 注册 SampleApi 策略，要求已认证并检查所有 scope 声明，按空格拆分后精确匹配 sample_api。用户专用接口拒绝 `gty=client_credentials`，按业务要求追加权限检查。
- 依次调用 `app.UseRouting()`、`app.UseCors()`、`app.UseAuthentication()`、`app.UseAuthorization()`、`app.MapControllers()`。在继承 ControllerBase 的控制器上标注 `[ApiController]`、`[Route("api/me")]` 和 `[Authorize(Policy = "SampleApi")]`，用 `[HttpGet]` 返回当前用户标识 sub 和实际权限。

可复用 [ApiSampleService 的 JwtBearer、会话检查和授权策略](src/Services/ApiSampleService/Program.cs)。该示例使用 Minimal API，MVC 项目按上文注册控制器并应用策略。参考 [ASP.NET Core JWT Bearer 配置](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication)。

### 验证接口

使用有效用户令牌请求 `GET /api/me` 应返回 200。缺少令牌、令牌过期或受众错误应返回 401。身份有效但权限不足应返回 403。在其他应用退出 IAM 后，使用原用户令牌再次请求应返回 401。

## 3. SPA 前端对接

浏览器直接向 IAM 换码。确认 IAM 发现文档、JWKS、令牌端点及业务 API 允许前端来源 `https://app.xxx.com` 跨域访问。部署时为前端路由配置 `index.html` 回退。

### 按框架选择类库和配置

三种框架均设置 `authority` 为 IAM 地址、`scope` 为第 1 章中已分配给应用的作用域（本例为 `openid profile sample_api`）。表中的客户端 ID 仅作示例，登录回调和退出返回均填写完整 URL。

| 框架 | 安装与初始化 | 客户端与流程配置 | 登录回调与退出返回配置 | 状态共享和路由控制 |
| --- | --- | --- | --- | --- |
| React | `npm install oidc-client-ts`，创建单例 `new UserManager(settings)` | `client_id: 'react_spa'`、`response_type: 'code'`、`disablePKCE: false`、`automaticSilentRenew: false` | `redirect_uri`、`post_logout_redirect_uri` | 用 Context 共享身份，受保护路由等待初始化，避免 StrictMode 重复换码 |
| Angular | `npm install angular-auth-oidc-client`，注册 `provideAuth({ config }, withAppInitializerAuthCheck())` | `clientId: 'angular_spa'`、`responseType: 'code'`、`silentRenew: false` | `redirectUrl`、`postLogoutRedirectUri` | 通过 `OidcSecurityService` 读取状态，异步 `CanActivateFn` 等待初始化 |
| Vue 3 | `npm install oidc-client-ts`，创建单例 `new UserManager(settings)` | `client_id: 'vue_spa'`、`response_type: 'code'`、`disablePKCE: false`、`automaticSilentRenew: false` | `redirect_uri`、`post_logout_redirect_uri` | 用组合式函数共享身份，在 Vue Router 的 `beforeEach` 中等待初始化 |

### 登录、调用 API 与退出

1. **初始化**。登录回调、退出页和错误页允许匿名访问。启动或刷新时只初始化一次，所有守卫等待同一结果。React 和 Vue 3 在登录回调执行 `signinRedirectCallback()`，其他页面用 `getUser()` 恢复身份。Angular 由初始化器处理回调和恢复，避免再次调用 `checkAuth()`。
2. **尝试单点登录**。进入受保护页面时若无有效令牌，保存站内目标路径，用 `prompt=none` 发起一次浏览器顶层授权。React 和 Vue 3 调用 `signinRedirect({ prompt: 'none', state: { returnTo } })`，Angular 调用 `authorize(undefined, { customParams: { prompt: 'none' } })`。由类库处理 PKCE 和回调校验。成功后清除回调参数，仅恢复校验过的同源站内路径。
3. **交互登录**。收到 `login_required` 或 `consent_required` 时显示“SSO 登录”按钮。点击后调用同一授权方法并去掉 `prompt=none`。回调、错误和退出页禁止自动授权，避免循环跳转。
4. **加载权限**。仅向受信任的业务 API 发送 `Authorization: Bearer <access_token>`。React 和 Vue 3 读取 `user.access_token`，Angular 使用 `getAccessToken()`。请求 `GET /api/me` 确认身份和权限后再放行路由。并发守卫共享请求，切换账号或退出时清空缓存。
5. **处理异常**。401 清除本地身份和权限，提示重新登录。403 显示无权限，网络异常提供重试。窗口恢复焦点时，已登录则复查接口，登录页可再尝试一次静默授权，无需轮询。
6. **退出**。React 和 Vue 3 调用 `signoutRedirect()`，在退出回调执行 `signoutRedirectCallback()`。Angular 调用 `logoff().subscribe()`。退出后清空本地状态，显示“已退出”和“返回登录页”。

联调时直接打开受保护链接，确认授权请求包含 `code_challenge_method=S256`，换码包含 `code_verifier` 且无密钥。验证刷新保留原页面、其他应用已登录时免输密码，以及跨系统退出后刷新无法进入。

参考 [UserManager](https://github.com/authts/oidc-client-ts/blob/main/src/UserManager.ts) 和 [仓库 Angular 配置](src/Services/FrontSampleService/src/app/app.config.ts)。

## 4. FastAPI + Jinja2

按[仓库 FastAPI 示例](src/Services/FastApiSampleService/app.py)设置以下环境变量。通过服务端密钥配置另行注入 `IAM_CLIENT_SECRET`（后台生成的客户端密钥）和 `SESSION_SECRET`（独立生成的会话密钥）。

```dotenv
IAM_ISSUER=https://iam.xxx.com
IAM_CLIENT_ID=fastapi_web
IAM_SCOPE="openid profile"
APP_ORIGIN=https://web.xxx.com
IAM_POST_LOGOUT_REDIRECT_URI=https://web.xxx.com/?logged_out=1
```

```text
请在当前服务端渲染项目接入 https://iam.xxx.com，使用 Authlib 和 OIDC 授权码 + PKCE S256。

1. 根据 APP_ORIGIN 生成登录回调 /auth/callback 和后台退出通知地址 /backchannel-logout，退出返回地址使用 IAM_POST_LOGOUT_REDIRECT_URI。三者与第 1 章的 Web 应用登记值逐项核对。
2. 保留或新建 Jinja2 登录页。每次访问或刷新受保护页面时，FastAPI 先验证服务端会话，再检查页面权限。已登录但无权限返回 403。首页或受保护页面无有效会话时，保存站内目标路径，用 prompt=none 尝试一次静默授权，成功后返回原路径。需要交互时显示“SSO 登录”按钮，点击后跳转 IAM。回调失败和退出页不再自动重试。回调中使用 Authlib 校验 state、nonce 和 ID Token，服务端以 client_secret_post 和本次登录的 code_verifier 换取令牌。
3. 服务端保存令牌和会话，浏览器只保存 Secure、HttpOnly、SameSite=Lax 的会话标识。业务请求验证会话，写操作防护 CSRF。
4. 用户退出时清除本地会话并发起 IAM 退出。接收 IAM POST 的 logout_token，使用 JWKS 验签，校验 iss、aud、iat、exp、退出事件和 sid，拒绝 nonce，按 jti 防重放并按 sid 撤销会话。退出页显示“已退出”和“返回登录页”。
5. 同一浏览器双向测试首次登录、跨系统免输密码、退出及重新登录。分别验证后端会话和旧访问令牌何时失效。
```

## 5. 登录后读取令牌、用户资料和应用权限

| 对接需求 | 数据来源 | 关键字段 |
| --- | --- | --- |
| 确认登录用户、读取签发时的角色 | OIDC 客户端校验后的 `id_token` | `iss`、`sub`、`roles` |
| 访问业务 API | `access_token` | `aud`、`scope`、`client_id` |
| 获取当前用户资料、角色和所属组织 | `GET /connect/userinfo` | `sub`、`roles`、`organizations` |
| 获取当前用户在各应用的权限码 | `GET /connect/permissions` | `clientId`、`menus`、`buttons`、`business` |

以下示例沿用第 1 章的 `react_spa`。为了展示邮箱，示例额外申请并获准了 `email`。所有用户、时间和权限码均为示例值。

### 5.1 用户令牌的 JWT 载荷

授权码登录后，`access_token` 解码得到的主要字段如下。解码只能查看内容，业务 API 仍须按第 2 章验证令牌。

```json
{
  "iss": "https://iam.xxx.com",
  "sub": "11111111-1111-4111-8111-111111111111",
  "aud": ["sample_api", "IAM.SELF"],
  "client_id": "react_spa",
  "scope": "openid profile email sample_api",
  "sid": "session-example",
  "name": "lin",
  "email": "lin@example.com",
  "roles": ["Editor"],
  "iat": 1797897600,
  "nbf": 1797897600,
  "exp": 1797901200
}
```

| 字段 | 含义和读取方式 |
| --- | --- |
| `iss`、`sub` | 签发方和用户 ID。用两者关联本地账号，用户名和邮箱可能变更。 |
| `aud` | 访问令牌的目标资源，可能是字符串或数组。包含应用获准访问的资源名称，也可能含部署配置的默认受众。 |
| `client_id`、`scope` | 发起请求的应用和获准的作用域。按空格拆分 `scope` 后逐项匹配。 |
| `sid` | 登录会话标识，有会话时返回。设备授权流程可能没有此字段，并通过 `gty` 标明授权类型。 |
| `name`、`email` | IAM 用户名和账号邮箱。邮箱有值时写入用户令牌。 |
| `roles` | **角色名称字符串数组**。单个角色仍为数组，无角色为 `[]`。用户令牌只使用此字段，省略 `role` 和微软角色声明 URI。 |
| `iat`、`nbf`、`exp` | 签发、生效和过期时间，均为 Unix 时间戳，单位为秒。 |

升级时先确认各业务 API 使用 ASP.NET Core JwtBearer 的默认声明映射。它会把令牌中的 `roles` 映射为 `ClaimTypes.Role`，应用代码无需自行读取 JWT 原始字段。可以直接使用 `User.IsInRole("Editor")` 或 `policy.RequireRole("Editor")`。默认映射也会将 `sub` 和 `email` 分别映射为 `ClaimTypes.NameIdentifier` 和 `ClaimTypes.Email`。管理台直接解析 JWT，只含旧角色声明的令牌需刷新或重新登录。客户端凭据模式没有用户角色。

仓库示例中，Angular 从访问令牌读取角色，ASP.NET Core 的 `/api/protected` 从已验证的用户声明返回角色。FastAPI 从 Authlib 校验后的 ID Token 读取角色并保存在服务端会话中。

令牌中的 `roles` 是角色名数组，例如 `["Editor", "Reviewer"]`。下一节 UserInfo 的同名字段是对象数组，含角色 ID、名称和标识，请分别解析。

获准 `openid` 时还会签发 `id_token`。它同样包含签发方、用户 ID、用户名、`roles` 字符串数组和时间字段，邮箱和会话标识按实际情况返回。`aud` 为当前客户端 ID（如 `react_spa`），授权请求传入 `nonce` 时会原样返回。不要依赖 ID Token 提供 `scope`、`client_id` 或权限码。角色变更后，已签发令牌的内容保持不变，新令牌才反映最新角色。

**为什么同一枚访问令牌能调用 IAM 接口？** 当前 IAM 签发访问令牌时，会把 `Authentication:Jwt:ValidAudiences` 配置的默认受众（默认值为 `IAM.SELF`）加入 `aud`。IAM 用同一个配置值校验受众。业务 API 仍应校验自己的资源名称，例如 `sample_api`。

`IAM.SELF` 是受众标识，不授予业务权限。`GET /connect/permissions` 无需额外的 `permissions` 作用域。IAM 还会校验签名、签发方、有效期和用户身份。授权码登录的用户会话被撤销后，即使令牌尚未过期，请求也会返回 401。

### 5.2 获取用户资料、角色与组织

以下两个接口都向 IAM 发起请求，使用当前用户的访问令牌。不要传 ID Token、刷新令牌或客户端凭据模式的令牌。无需传入用户 ID。

```http
GET /connect/userinfo HTTP/1.1
Host: iam.xxx.com
Authorization: Bearer <access_token>
```

成功返回 HTTP 200，响应体直接是用户对象。

```json
{
  "sub": "11111111-1111-4111-8111-111111111111",
  "name": "lin",
  "preferred_username": "lin",
  "userName": "lin",
  "adUserName": "lin.ad",
  "displayName": "林晓",
  "position": "产品经理",
  "description": "负责订单系统",
  "email": "lin@example.com",
  "roles": [
    {
      "id": "22222222-2222-4222-8222-222222222222",
      "name": "Editor",
      "identifier": "EDITOR"
    }
  ],
  "organizations": [
    {
      "id": "33333333-3333-4333-8333-333333333333",
      "name": "产品部",
      "identifier": "/33333333-3333-4333-8333-333333333333/"
    }
  ]
}
```

- `sub` 始终返回，应与 ID Token 中的 `sub` 一致。
- 获准 `profile` 后，`name`、`preferred_username`、`userName` 均为 IAM 用户名。`adUserName` 为域账号，`displayName` 为显示名，`position` 为职位，`description` 为描述。
- `profile` 还会返回 **角色和组织对象数组**。角色的 `identifier` 为规范化角色名，组织的 `identifier` 为组织层级路径。组织移动后路径可能改变，持久关联请使用 `id`。数组只列出用户直接关联的组织。
- `email` 单独受同名作用域控制。未授权或值为 null 的字段会省略。已获准 `profile` 但没有角色或组织时，相应数组为 `[]`。

### 5.3 按应用获取当前用户的权限

```http
GET /connect/permissions HTTP/1.1
Host: iam.xxx.com
Authorization: Bearer <access_token>
```

成功返回 HTTP 200，响应体直接是应用分组数组。接口汇总当前用户通过角色获得的权限，同一应用同一类别内的权限码会去重。

```json
[
  {
    "clientId": "fastapi_web",
    "menus": ["reports"],
    "buttons": [],
    "business": ["reports.read"]
  },
  {
    "clientId": "react_spa",
    "menus": ["orders"],
    "buttons": ["orders.export"],
    "business": ["orders.approve"]
  }
]
```

先用应用登记的客户端 ID 精确匹配 `clientId`，再按类别判断权限。不要取数组第一项，也不要合并其他应用的同名权限。

```ts
const app = permissions.find(item => item.clientId === 'react_spa');
const showOrders = app?.menus.includes('orders') ?? false;
const showExport = app?.buttons.includes('orders.export') ?? false;
const canApprove = app?.business.includes('orders.approve') ?? false;
```

`menus`、`buttons`、`business` 分别为菜单、按钮和业务权限码数组。未归属应用的权限不会返回。没有任何应用权限时返回 `[]`，找不到当前应用时按无权限处理。前端用这些结果控制界面，业务 API 仍需校验操作权限。

两个接口遇到无效或过期访问令牌时返回 HTTP 401。UserInfo 在用户不存在时返回 HTTP 404。请求失败时不要沿用上一位用户的资料和权限。
