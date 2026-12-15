# PT0004 数据初始化与迁移编排重构

- 迭代：V1
- 来源：[PD0004](../../UserStory/V1/PD0004-DataInitializationRefactor.md)
- 状态：done，进度 6/6

- [x] TASK-001 升级 `Perigon.PostgreSQL` 与 `perigon.postgresql.tools` 到 0.4.3，恢复工具并读取迁移列表。
- [x] TASK-002 参照示例项目把 IAMMod 的种子逻辑迁移到模块根目录 `InitModule.cs`，由 ApiService 初始化 Worker 在迁移后统一调用。
- [x] TASK-003 删除 `MigrationService` 项目与 AppHost 编排引用，同步解决方案和部署文档。
- [x] TASK-004 修复工作树既有编译错误：`IUserContext.RoleIds`、`WebConst` 限流常量、RSA/CacheService 帮助类迁移、分页字段可空化。
- [x] TASK-005 按示例项目把筛选接口改为 Endpoint + POST JSON 绑定，移除 `FilterQuery`，清理反射与 AOT 风险代码。
- [x] TASK-006 完成全量构建、枚举 XML/OpenAPI 与 Native AOT 发布验证，并同步文档。

## 实现与验证

### TASK-001（done）

- `Directory.Packages.props` 的 `Perigon.PostgreSQL` 从 0.4.0 升到 NuGet 最新稳定版 0.4.3；`.config/dotnet-tools.json` 的 `perigon.postgresql.tools` 从 0.4.0 升到 0.4.3。
- 验证：`dotnet tool restore` 输出“perigon.postgresql.tools”(版本“0.4.3”)已还原；`dotnet perigon --version` 输出 `0.4.3`。
- 验证：`pwsh ./scripts/Migrations.ps1 List` 输出 `20261215084700229_Init`，退出码 0。

### TASK-002（done）

- 新增 `src/Modules/IAMMod/InitModule.cs`：把原 `InitHostService` 的签名密钥、OAuth 作用域/客户端、默认管理员/角色、权限目录种子逻辑整体迁入模块根目录静态类，入口接收现有 `DefaultDbContext`、`CancellationToken` 及配置/环境/日志依赖，仍用事务与 advisory lock 保证幂等和原子性。
- IAM 模块在 `ModuleExtensions.cs` 注册 `Func<DefaultDbContext, CancellationToken, Task>`；ApiService 的 `DatabaseInitializationWorker` 先 `MigrateAsync` 再执行模块委托，`Program.cs` 注册为 hosted service。
- 删除 `InitHostService.cs`。
- 0.4.3 的 `SqlCommand` 使用 `FormattableString`，advisory lock 语句按该契约传参。

### TASK-003（done）

- 删除 `src/Services/MigrationService/` 整个项目目录，移除 `IAM.slnx` 中的项目条目。
- `AppHost.cs` 删除迁移资源、`WaitForCompletion`、`Authentication__Issuer` 注入与数据库/缓存引用；改为 `ApiService` 直接 `WithReference(...).WaitFor(...)` 数据库与缓存。
- `README.md` 和 `docs/Development/V1/管理后台统一认证使用说明.md` 同步到新的 ApiService 初始化链路与 `IAMMod.InitModule` 入口。
- 验证：源码中无 `MigrationService` / `InitHostService` 引用；`dotnet build src/AppHost/AppHost.csproj --nologo -v:q` 退出码 0。

### TASK-004（done）

- `UserContext` 实现 `IUserContext.RoleIds`，从 `role_id` 声明解析；`WebConst` 恢复 `TokenEndpoint`、`DeviceEndpoint` 限流策略名。
- `RSAHelper` 新增 `GenerateKeys`、`ImportPrivateKey`，替换 `HashCrypto.GenerateRsaKeyPair` / `ImportRsaPrivateKey` 的 4 处调用；`JwtService` 恢复接受 `SigningCredentials` 的重载，保留管理后台 RSA 签发链路。
- `CacheService` 新增带过期时间的读穿重载 `GetOrCreateWithExpirationAsync`，修复 3 处调用点。
- 12 个 Manager 按示例项目的 `GetValueOrDefault(1/20)` 模式处理可空分页；`PermissionManager` 改为静态 `OrderBy(Code)`，移除动态排序字典。

### TASK-005（done）

- 筛选接口由 GET query 改为 POST JSON body，包括审计、组织、权限、资源、角色、作用域、会话、用户和客户端接口。Handler 保持具名 `public static`/`private static` typed 方法，复杂 DTO 直接作为 body 参数绑定。
- 删除 `FilterQuery.cs` 与所有 `[AsParameters]` 筛选绑定；OAuth authorize 的 `[AsParameters]` 作为 query 绑定保留。
- 删除无调用点的反射代码：`EnumHelper`、`EntityFramework.Extensions.PartialUpdateAsync`、`UniversalDbFactory`、`JsonHelper`/`SimpleHttp` 的 object 重载。
- Angular 12 个 service 方法保持签名不变，改为 POST 并发送 camelCase 过滤对象；空值使用 `null` 而非空串，避免绑定到 `int?`/枚举失败。

### TASK-006（done）

- 验证：`dotnet build IAM.slnx --nologo -v:q` 退出码 0，0 error。
- 验证：`dotnet publish src/Services/ApiService/ApiService.csproj -c Release -r win-x64 --self-contained true --nologo -v:q` 退出码 0；仅剩既有实体 CS8618 与 `Microsoft.Extensions.Caching.Hybrid` 的 IL2104/IL3053/IL2026 警告，本次删除反射代码未新增 IL 警告。
- 验证：发布目录 `enum-meta.generated.xml` 8144 字节、含 23 个 `<enum>` 条目；`EnumSchemaTransformer` 只读取构建期内嵌 XML，不反射枚举字段。
- 验证：原生进程 `/health`、`/alive`、`/openapi/v1.json` 均返回 200；OpenAPI 中 `/api/Users/filter` 存在 POST 且 `/api/Users` 的 GET 已移除；3 个枚举 schema 带 `oneOf`/`const`，示例 `Entity.IAMMod.ClientRegistrationStatus` 的 `const=0`。
- 验证：`cd src/ClientApp/WebApp && pnpm build` 退出码 0（保留预算与 qrcode CommonJS 既有告警）；`pnpm test -- --runInBand` 7 套 16 项全部通过。

## AOT evidence

- Native AOT publish 通过并实际启动原生进程；健康端点、OpenAPI 与枚举常量元数据均已运行验证。
- 反射/程序集扫描/动态 JSON 回退路径已删除或提供 `JsonTypeInfo` 重载；未使用 warning suppression 或 linker descriptor 掩盖问题。

## 剩余风险

- `Microsoft.Extensions.Caching.Hybrid` 11.0.0 自身仍有 trim/AOT 警告，属第三方依赖既有问题。
- `IUserContext.RoleIds` 从 `role_id` 声明读取，当前签发链路尚未写入该声明；暂无业务消费者，后续模块按角色 ID 授权时需同步补充声明。

## 2026-12-15 重建迁移基线

- [x] SC-001 / SC-002 删除旧迁移和快照，执行 `./scripts/Migrations.ps1 Add Init`、`List`、`Script -Output .artifacts/init.sql`。只列出 20261215084700229_Init。独立空库执行 SQL 成功，24 张业务表、23 个外键。
- [x] 将策略默认值种子迁入 InitModule 的事务锁内，优先于签名密钥检查。执行 `dotnet build src/Services/ApiService --no-restore` 和 Linux x64 Native AOT Release 发布通过。第二个空库由原生服务自动迁移，默认授权 30 天，改为 19 天后重启仍是唯一一条且保留 19 天。两次 OpenAPI 均返回 200。HybridCache 仍有 AOT/Trim 告警。
- 差异评估：按当前模型生成，部分原长度受限列变为 text。相对重建前快照，ClientPermissions、ClientResources、ClientScopes、OrganizationUsers、RolePermissions、UserLogins、UserRoles、UserTokens 的复合唯一索引和 ClientSecrets 的 ClientId/RevokedAt 索引不再生成。相应组合无原数据库唯一性保障。未改实体约束，未操作已有部署数据库。
