# PT0005 React + ASP.NET Core 跨站 SSO 示例

- 迭代：V1
- 来源：[PD0005](../../UserStory/V1/PD0005-ReactAspNetCrossSiteSso.md)
- 状态：in-progress，进度 5/7

- [x] TASK-001 确认示例目录、React 工具链、ASP.NET Core API 目标框架和开发入口；按规划使用 IAM `https://localhost:9900`、现有 Angular 站点 `http://localhost:4201`、React 站点 `http://127.0.0.1:4202`、React API `https://localhost:9002`，用于本地不同主机来源验证，不覆盖现有 Angular 示例。
- [x] TASK-002 为 React 示例 API、现有 Angular 站点 A 和 React 站点 B 设计并实现 OIDC Authorization Code + PKCE 配置，使用独立 client id、redirect URI、post logout URI、scope 和 API resource；SPA 不包含 client secret。授权端点参数改为标准 query binding。
- [x] TASK-003 在 IAM 初始化种子中加入 `ReactSampleClient`、`ReactSampleAPI` scope/resource，保证幂等，并让 ApiService 初始化后可直接使用；客户端实体列映射与现有迁移一致，开发初始化仅在客户端不存在时创建，不覆盖现有客户端。
- [x] TASK-004 将示例 API、现有 Angular 站点 A、React 站点 B 接入 AppHost；配置 API 的 Authority/Audience/scope 校验和站点到 API 的受保护调用。
- [ ] TASK-005 实现并验证首次登录、跨站免密 SSO、授权拒绝、回调地址错误、CORS 错误、错误 audience/缺少 scope、令牌过期和本地/全局注销场景。
- [x] TASK-006 编写 React + ASP.NET Core 接入与排障文档，准确区分 redirect URI、CORS、站点本地会话、IAM SSO 会话、Access Token/Refresh Token 与全局注销；记录本地不同主机地址和未验证项。
- [ ] TASK-007 执行与影响面匹配的验证：AppHost 启动与资源健康检查、API/前端构建、浏览器或自动化 SSO 验收；若 API 使用 Native AOT 相关能力，执行 Release Native AOT publish 并记录警告和未覆盖项。

## 追踪与完成条件

| 来源 | 任务 | 代码/文档证据 | 验证 |
|---|---|---|---|
| REQ-001, REQ-004 | TASK-001, TASK-002, TASK-004 | React/API 项目、AppHost、OIDC 配置 | Angular 登录后 React 免重复输入密码，React 显示 `admin` |
| REQ-002, REQ-003 | TASK-002, TASK-003, TASK-006 | `ReactSampleClient`、`ReactSampleAPI`、本地地址和接入文档 | 首次授权确认、客户端隔离和回调配置已验证 |
| REQ-005 | TASK-004, TASK-005 | React API Bearer/Audience/scope 配置 | React API 200；匿名 401；Angular `SampleAPI` token 调用 401；其他失败路径待验证 |
| REQ-006 | TASK-005, TASK-006 | Logout `[AsParameters]`、`LogoutRequestDto` `[FromQuery]`、本地/全局注销边界文档 | React 注销和重新授权需密码已验证；其他站点令牌不会立即清除，注销广播/实时 JWT 撤销待验证 |
| REQ-007 | TASK-004, TASK-007 | AppHost 编排；React API 与 IAM final AOT publish | 两项 publish 均退出 0；win-x64 Native AOT 原生产物尚未运行 |

## AOT 影响

ReactApiSampleService 在最终代码完成后 Release Native AOT publish 已退出码 0。IAM `ApiService` 在授权确认安全修复后 Release Native AOT publish 也已退出码 0，仍有既有 `Microsoft.Extensions.Caching.Hybrid` 的 `IL2026`、`IL3053`、`IL2104` 警告。两项 win-x64 Native AOT 原生产物尚未运行；React 构建不属于 Native AOT 范围。

## 实现与验证记录

### 2026-12-10：接入提示词与 README 同步

- 新增根目录 `usage.md`，提供 SPA 和 FastAPI/Jinja2 的 IAM SSO 接入提示词；README 修正失效链接、依赖版本、迁移描述，并补充 React 示例入口。
- 按 Vue、Angular、React、FastAPI 分别补充 OIDC 客户端推荐及官方链接；提示词要求检查兼容性、优先复用已有类库，并说明服务端会话存储边界。
- 对照 IAM 源码、现有示例和类库资料补充兼容性限制：token 端点须用 `client_secret_post`、`oidc-client-ts` 3.3.0 的 ID Token 校验缺口，以及静默登录和登出边界；未新增端到端验证。
- 依据 RFC 9700、RFC 10017 更新类库选择与提示词：前后端分离应用优先 BFF，按后端技术栈推荐 OIDC 库；浏览器直连保留为条件方案，现有联调证据不变。
- 验证：核对提示词与现有第三方接入说明、Discovery、React 示例和当前配置；检查 Markdown 本地链接及差异。仅修改文档，未运行构建或端到端测试，Native AOT 无影响。原任务进度及未验证项保持不变。

### 已实现

- `src/Services/ReactSampleService/` 提供 React 站点，`src/Services/ReactApiSampleService/` 提供 ASP.NET Core API；`src/AppHost/AppHost.cs` 已编排两项资源并接入 IAM API 项目依赖。
- `src/Modules/IAMMod/InitModule.cs` 增加开发环境 `ReactSampleClient`、`ReactSampleAPI` scope/resource 和关联关系。初始化先按 client id 查询，已有客户端时直接跳过，不覆盖已有客户端配置。
- `src/Definition/Entity/IAMMod/Client.cs` 修正客户端标识、RedirectUris、PostLogoutRedirectUris 的列映射，使实体模型与现有迁移列一致。
- `AuthorizeRequestDto` 使用 `[FromQuery]` 绑定 OAuth/OIDC 标准 query 参数；Discovery/JWT signing-key resolver 同时兼容 PKCS#1 与 SubjectPublicKeyInfo（SPKI）公钥格式。
- `PermissionManager.GetCurrentUserPermissionsAsync` 修复权限所属客户端查询，Angular `GET /api/Permissions/user-permissions` 已返回 200。
- `OAuthEndpoints` 的 Logout handler 使用 `[AsParameters]`，`LogoutRequestDto` 使用 `[FromQuery]`，修复浏览器 OIDC 登出参数绑定。
- 授权确认流程移除客户端提交 `consent_granted=true` 的信任绕过，只依据服务端已有授权记录判断是否可跳过确认；安全回归已通过：未授权 `AdminWebClient` 的有效授权请求即使携带 `consent_granted=true`，登录后仍进入授权确认。

### 已验证

- 浏览器流程已验证：Angular 站点登录后访问 React 站点时无需再次输入密码，但首次使用 `ReactSampleClient` 仍会出现该客户端自己的授权确认。
- JWKS 公钥恢复已验证，签名公钥可重新转换并用于发现/令牌校验链路。
- 端到端验证已通过：Angular 登录后显示已登录；同一浏览器访问 React 后显示 `admin` 且无需再次输入密码；React 受保护 API 返回 200；匿名请求返回 401；使用 Angular `SampleAPI` token 调用 React API 返回 401；允许与不允许的 CORS 来源均已验证；JWKS RSA 公钥发布正常。
- 本地启动和账号：执行 `aspire start --non-interactive`；全新开发数据库使用 `admin@default.com / Perigon.2026`，已有账户密码不会被初始化重置；React 首次访问自动跳转授权，首次使用客户端需要授权确认。
- Native AOT：React API 在最终代码完成后 Release publish 已退出码 0；IAM `ApiService` 在授权确认最终修复后 Release publish 也已退出码 0，保留既有 `Microsoft.Extensions.Caching.Hybrid` 的 `IL2026`、`IL3053`、`IL2104` 警告，原生产物尚未运行。
- 构建：在 `src/Services/ReactSampleService` 执行 `pnpm build` 通过；`dotnet build src/Services/ReactApiSampleService/ReactApiSampleService.csproj --nologo -v:q` 通过。
- 注销与失败路径已部分验证：React 注销返回 React 首页且显示未登录；再次发起授权时要求重新输入 IAM 密码；未注册 `redirect_uri` 返回 `invalid_request`；Angular 权限查询返回 200。

### 未完成

- 用户拒绝授权、过期令牌、刷新令牌以及其他站点的注销联动尚未完成验证，TASK-005 保持未完成。
- 其他站点已经持有的 Access Token/Refresh Token 不会因当前站点注销而立即从浏览器或 API 侧清除、跨站全局注销广播或 JWT 实时撤销仍没有最终验证结论。两项 Native AOT publish 均已退出 0，但原生产物运行待复测；TASK-005、TASK-007 保持未完成。

## 阻塞与待确认

- 当前开发端口和站点命名已按实现落地；真实部署域名、生产 CORS 和 HTTPS 回调仍待后续配置确认。
- 当前文档不假设跨顶级域共享 Cookie；跨域 SSO 以 IAM 授权跳转和 IAM 会话为标准路径。
- 2026-12-06：接入文档补充各客户端重新授权、JWT 声明、Refresh Token 和浏览器存储边界；此次为文档同步，未新增运行验证。
