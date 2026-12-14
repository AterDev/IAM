# ProjectTracking-2026-12

- Git 用户：`niltor`
- 当前迭代：V1
- 本跟踪记录仅反映当前用户当月工作，不代表项目整体进度。

## 任务索引

- `docs/Development/V1/PT0008-AgentGuidance.md` — 状态 `done`，进度 `2/2`；来源 `docs/UserStory/V1/PD0008-AgentGuidance.md`。

- `docs/Development/V1/PT0007-AdminNavigation.md` — 状态 `done`，进度 `2/2`；来源 `docs/UserStory/V1/PD0007-AdminNavigation.md`。

- `docs/Development/V1/PT0006-BffSamples.md` — 状态 `done`，进度 `6/6`；来源 `docs/UserStory/V1/PD0006-BffSamples.md`。

- `docs/Development/V1/PT0004-DataInitializationRefactor.md` — 状态 `done`，进度 `6/6`
- 来源：`docs/UserStory/V1/PD0004-DataInitializationRefactor.md`
- `docs/Development/V1/PT0005-ReactAspNetCrossSiteSso.md` — 状态 `in-progress`，进度 `5/7`
- 来源：`docs/UserStory/V1/PD0005-ReactAspNetCrossSiteSso.md`

## 当前任务

- 2026-12-12：按 dev 分支实际项目结构、Aspire/Angular/Perigon 版本和测试状态校准 AGENTS.md 与仓库技能；本地技能链接和文档路径检查通过。仅文档变化，AOT not-affected，详见 PT0008。

- 2026-12-11：补齐开发环境 FastAPI 客户端种子及 AppHost 共享测试密钥；真实浏览器验证 FastAPI 和 ASP.NET BFF、React、Angular 之间 SSO、受保护 API 与退出，验证重启幂等和错误密钥拒绝；AppHost/IAM 构建及 IAM win-x64 AOT 发布通过。完整证据及未覆盖范围见 PT0006。

- 2026-12-11：修复旧菜单权限和首次播种赋值顺序；旧库重复启动及管理员页面显示已验证，Angular 构建、菜单单测和 IAM win-x64 AOT 发布通过。FastAPI 已纳入 AppHost，HTTPS 首页和登录跳转通过；实际登记客户端后的完整回调尚未复测，详见 PT0006/0007。

- PT0006：已完成两个服务端示例和四系统同浏览器 SSO 联调；尚未覆盖的生产和 IAM 原生 AOT 运行验证见 PT。

### `2026-12-10` — PT0006 / BFF 与 FastAPI 示例

- 按实际测试结果精简 `usage.md`，只保留三种接入方式的 AI 提示词；同步 README、示例文档导航和 PD/PT，不改变运行时代码或验证范围。

- 使用本机 Aspire + WSLc 完成跨系统 SSO：ASP.NET Core BFF 首次登录后，FastAPI、React、Angular 不再要求输入密码；BFF 用户标识一致、受保护 API 和退出流程通过。匿名请求、无效 CSRF、错误密钥及真实 JWKS 导入检查通过。
- 修复 ASP.NET OIDC 响应模式、回调斜杠和声明映射，修复 IAM JWKS 可选字段并在 AppHost 单独设置 IAM 管理令牌签发者；ASP.NET BFF 与 IAM 的 win-x64 Native AOT publish 均通过，IAM 保留既有 HybridCache 警告。IAM 原生登录运行和刷新/撤销等场景尚未覆盖。

- 更新 `usage.md` 和相关入口，区分三种接入方式并补充客户端登记、各服务配置、操作步骤和排障；此次仅改文档，未新增 IAM 运行验证或改变 PT 进度。
- 实现独立服务端 OIDC 客户端，令牌保存在服务端、PKCE 和 CSRF 防护；README/usage 已提供入口。
- ASP.NET Core 构建与 win-x64 AOT 发布成功；原生首页 200、无防伪令牌登出 400；NuGet 漏洞数据源访问受限产生 `NU1900`。FastAPI 的匿名/拒绝路径和模拟 Discovery 授权请求检查通过，存在上游弃用提示。
- 此项最初记录时尚未执行真实 IAM 联调；后续跨系统验证结果和 AOT 范围见 PT0006。

- PT0005：React + ASP.NET Core 跨站 SSO 示例。React/API、AppHost、开发种子和接入文档已实现；Angular → React 免重复输入密码、React 受保护 API、权限查询、CORS/JWKS 和授权确认安全回归已通过，注销联动和 Native AOT 原生产物运行仍待验证。

### `2026-12-10` — PT0005 / 接入提示词与 README

- 新增 `usage.md`，分别提供 SPA 和 FastAPI/Jinja2 接入 IAM 的 AI 提示词；同步 README 链接、依赖版本、迁移描述和 React 示例。
- 补充各前端框架及 FastAPI 的 OIDC 类库推荐、官方链接与会话安全边界；对照官方资料和仓库现有示例核实，未安装依赖或运行接入测试。
- 审查 IAM 与推荐类库的协议兼容性，记录 `client_secret_post` 要求、`oidc-client-ts` 3.3.0 校验限制以及静默登录和登出边界；未运行新增联调测试，Native AOT 不受影响。
- 依据 RFC 9700 / RFC 10017 调整推荐：Vue、Angular、React 优先采用 BFF，并按后端技术栈选用 OIDC 类库；保留现有兼容限制，未修改运行时代码或运行新联调测试。
- 验证：对照现有接入文档、Discovery 和示例配置，检查本地 Markdown 链接与差异；仅文档变更，未运行构建或端到端测试，Native AOT 无影响。PT 保持 `in-progress`，进度 `5/7`。

### `2026-12-06` — PT0005 / SSO 令牌说明

- 接入文档补充站点重新授权流程、各自令牌的声明与受众、有效期以及 Refresh Token 和浏览器存储的风险；未修改运行时代码或新增验证。PT 保持 `in-progress`，进度 `5/7`。

### `2026-12-02` — PT0005 / React + ASP.NET Core 跨站 SSO 示例

- 已新增 `ReactSampleService` React 站点与 `ReactApiSampleService` ASP.NET Core API，并由 AppHost 编排；规划地址为 `http://127.0.0.1:4202` 与 `https://localhost:9002`。
- IAM 开发初始化加入 `ReactSampleClient`、`ReactSampleAPI` scope/resource；仅在客户端不存在时创建，不覆盖现有客户端。Client 实体列映射与现有迁移保持一致。
- OAuth authorize DTO 改用标准 `[FromQuery]` 绑定；Discovery/JWT signing-key resolver 兼容 PKCS#1 与 SPKI 公钥格式。
- 验证：Angular 登录后访问 React 无需再次输入密码，但首次使用 React client 需要该客户端授权确认；JWKS 公钥恢复成功。
- 未完成：回调地址错误、用户拒绝授权、过期/刷新令牌、本地/全局注销联动；未形成跨站注销广播或 JWT 实时撤销结论。
- AOT：React 构建不属于 Native AOT；React API 最终 publish 已通过，IAM 授权确认修复后的 publish 已通过但原生产物尚未运行，不能标记为最终通过。

### `2026-12-02` — PT0005 / 端到端与跨源验证

- 验证：Angular 登录后显示已登录；同一浏览器访问 React 无需再次输入密码并显示 `admin`；React 受保护 API 返回 200；匿名请求返回 401；Angular `SampleAPI` token 调用 React API 返回 401。
- 验证：允许与不允许的 CORS 来源均符合预期；JWKS RSA 公钥发布正常。
- 未完成：回调地址错误、用户拒绝授权、过期/刷新令牌、本地/全局注销联动、跨站注销广播和 JWT 实时撤销；Native AOT 原生产物运行待验证。
- 验证：Angular `GET /api/Permissions/user-permissions` 返回 200；`ApiService` 与 `ReactApiSampleService` 的 Release Native AOT publish 命令均退出码 0，保留 HybridCache 的 `IL2026`、`IL3053`、`IL2104` 警告。
- 未完成：Native AOT 原生产物尚未运行，回调/授权拒绝/过期刷新令牌和注销联动仍待最终运行验证。

### `2026-12-02` — PT0005 / 注销与授权参数复测

- `OAuthEndpoints` Logout 增加 `[AsParameters]`，`LogoutRequestDto` 改用 `[FromQuery]`；React 注销返回首页并显示未登录，再次授权要求重新输入 IAM 密码。
- 验证：未注册 `redirect_uri` 返回 `invalid_request`；Angular `GET /api/Permissions/user-permissions` 返回 200。
- 边界：当前站点注销不会立即清除其他站点已有 Access Token/Refresh Token；跨站注销广播和 JWT 实时撤销仍无验证结论。
- AOT：Logout 后续授权确认修复已完成；最终 IAM publish 已在后续安全修复后退出 0，原生产物仍待运行。

### `2026-12-02` — PT0005 / 授权确认安全修复与最终发布

- 授权确认移除客户端提交 `consent_granted=true` 的信任绕过，仅依据服务端授权记录决定是否跳过确认。安全回归通过：未授权 `AdminWebClient` 的有效授权请求携带 `consent_granted=true` 时，登录后仍进入授权确认。
- 验证：React API 在最终代码完成后 Native AOT publish 退出 0；IAM 在授权确认修复后 Native AOT publish 退出 0。
- 警告：IAM 仍有既有 HybridCache `IL2026`、`IL3053`、`IL2104`；两项 win-x64 Native AOT 原生产物均未运行。
- 边界：其他站点已有 Access Token/Refresh Token 不会因当前站点注销立即清除；跨站注销广播和 JWT 实时撤销仍待验证。

## 实现记录

### `2026-12-01` — TASK-001 / 包与工具升级

- `Perigon.PostgreSQL` 与 `perigon.postgresql.tools` 从 0.4.0 升到 0.4.3。
- 验证：`dotnet tool restore`、`dotnet perigon --version` 输出 0.4.3；`pwsh ./scripts/Migrations.ps1 List` 输出 `20261120065735769_Init`，退出码 0。
- AOT：`not-affected`（工具与迁移元数据，未改变运行时绑定路径）。

### `2026-12-01` — TASK-002 / 模块 InitModule 与 ApiService Worker

- IAMMod、UserCenterMod 根目录新增 `InitModule.cs`；IAMMod 承接原 `InitHostService` 全部种子逻辑，UserCenterMod 提供空实现入口。
- ApiService 新增 `DatabaseInitializationWorker`，先迁移再遍历模块初始化委托；`Program.cs` 注册为 hosted service。
- 删除 `InitHostService.cs`、`InitUserCenterModService.cs`；`SqlCommand` 按 0.4.3 的 `FormattableString` 契约调整。
- 验证：随 `dotnet build IAM.slnx` 与 AOT 发布一同通过。

### `2026-12-01` — TASK-003 / 删除 MigrationService

- 删除 `src/Services/MigrationService/` 与 `IAM.slnx` 条目；AppHost 移除迁移资源与等待链，改为 ApiService 直接等待数据库/缓存；README 与排障文档同步。
- 验证：`dotnet build src/AppHost/AppHost.csproj --nologo -v:q` 退出码 0；源码无残留引用。

### `2026-12-01` — TASK-004 / 修复既有编译错误

- `UserContext` 实现 `IUserContext.RoleIds`；恢复 `WebConst` 限流常量；`RSAHelper` 替代旧 HashCrypto RSA API；`JwtService` 恢复 `SigningCredentials` 重载保留 RSA 签发；`CacheService` 补齐带过期时间的读穿重载。
- 12 个 Manager 按示例项目用 `GetValueOrDefault(1/20)` 处理可空分页；`PermissionManager` 改为静态 `OrderBy(Code)`。
- 验证：`dotnet build IAM.slnx --nologo -v:q` 退出码 0、0 error。

### `2026-12-01` — TASK-005 / POST 筛选与 AOT 清理

- 20 个筛选接口改为 POST JSON body，删除 `FilterQuery.cs` 与筛选 `[AsParameters]`；Angular 12 个 service 同步 POST + camelCase 过滤对象。
- 删除 `EnumHelper`、EF 反射式 `PartialUpdateAsync`、`UniversalDbFactory`、`JsonHelper`/`SimpleHttp` 的 object 反射重载。
- 验证：`pnpm build` 退出码 0；`pnpm test -- --runInBand` 7 套 16 项通过；AOT 发布无新增 IL 警告。

### `2026-12-01` — TASK-006 / 验证与 AOT 证据

- `dotnet publish src/Services/ApiService/ApiService.csproj -c Release -r win-x64 --self-contained true` 退出码 0。
- 发布产物含 `enum-meta.generated.xml`（8144 字节、23 个 enum）；原生进程 `/health`、`/alive`、`/openapi/v1.json` 均 200。
- OpenAPI：`/api/Users/filter` 存在 POST、`/api/Users` GET 已移除；3 个枚举 schema 带 `oneOf`/`const`，示例 `ClientRegistrationStatus.const=0`。

## 阻塞与下一步

- 无阻断项。剩余风险：`Microsoft.Extensions.Caching.Hybrid` 11.0.0 自身仍有 trim/AOT 警告；`role_id` 声明尚未写入签发链路，当前无业务消费者。

- 2026-12-01：IAM MiniApi 基线同步，OpenAPI、依赖与后端模块资源前缀已调整，解决方案构建通过。

- 2026-12-01：IAM 与 UserCenter 前端模块拆分、双语结构和 Angular 生产构建通过。

- 2026-12-14 [PT0005](../../Development/V1/PT0005-ReactAspNetCrossSiteSso.md)、[PT0006](../../Development/V1/PT0006-BffSamples.md)、[PT0008](../../Development/V1/PT0008-SingleLogout.md) Angular SPA 与 FastAPI 使用授权码和 PKCE，管理端支持四种配置。双向登录退出、管理 API、服务令牌、前端构建及 win-x64 AOT 发布通过。ApiService 有依赖裁剪警告。
- 2026-12-14 [PT0008](../../Development/V1/PT0008-SingleLogout.md) 增加开发普通用户和预授权。Edge 自动跨系统登录、退出和权限边界验证通过。Angular 构建、ApiService win-x64 AOT 发布通过，依赖有 IL2104。
- 2026-12-14 [PT0005](../../Development/V1/PT0005-ReactAspNetCrossSiteSso.md) 补充刷新及路由权限接入提示词，核对两个提示词块和 Git 差异格式。仅文档，无 AOT 影响。
