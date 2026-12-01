# ProjectTracking-2026-12

- Git 用户：`niltor`
- 当前迭代：V1
- 本跟踪记录仅反映当前用户当月工作，不代表项目整体进度。

## 当前任务

- `docs/Development/V1/PT0004-DataInitializationRefactor.md` — 状态 `done`，进度 `6/6`
- 来源：`docs/UserStory/V1/PD0004-DataInitializationRefactor.md`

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
