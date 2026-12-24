# PT0003 MiniApi 基础架构同步

- 迭代：V1
- 来源：[PD0003](../../UserStory/V1/PD0003-MiniApiFoundation.md)
- 状态：done，进度 3/3

- [x] TASK-001 对齐源生成器、OpenAPI、基础服务和 Aspire 17 编排并验证解决方案构建。
- [x] TASK-002 对齐管理前端和 OIDC 示例的依赖并验证生产构建。
- [x] TASK-003 发布并启动 Windows x64 ApiService，核对 OpenAPI 枚举元数据和健康端点。

## 实现与验证

- SourceGeneration 1.1.5 生成并嵌入枚举 XML。ApiService 输出 OpenAPI 3.1 数值枚举注解并保留原有全限定 schema ID。`IAM.slnx` 移除了未被引用的旧分析器项目条目。
- AppHost 补齐 Aspire 17 的 AppHost 与 Dotnet 引用，改用 `AddDotnetProject`。保留 IAM 的数据库迁移、OAuth 颁发者和示例应用依赖。
- PostgreSQL 连接池使用 Npgsql 注册和 OpenTelemetry，继续读取宿主连接配置。修复请求错误状态和 MFA 流程的空值契约。迁移工具版本与运行时 0.4.0 一致。
- `dotnet build IAM.slnx` 使用公开 NuGet 源和独立包缓存成功，保留业务实体的 34 条 CS8618 告警。CI 构建也改用公开源。`dotnet tool restore` 和 `pwsh ./scripts/Migrations.ps1 List` 成功。
- `dotnet publish src/Services/ApiService/ApiService.csproj -c Release -r win-x64 --self-contained true` 成功，保留 HybridCache 的裁剪和 AOT 告警。原生进程的 `/health`、`/alive`、`/openapi/v1.json` 均返回 200，验证枚举成员的数字 `const`。未连接 PostgreSQL 验证业务流程。
- MigrationService 和 ApiSampleService 的 Windows x64 Native AOT 发布通过。ApiSampleService 原生进程的公开和受保护接口分别返回 200 和 401。MigrationService 仅验证发布。
- 管理前端更新 Angular、Material/CDK、CLI 22.3.0，TypeScript 6.0.3 和 pnpm 10.33.2。使用显式 `src/*` 路径映射。现有页面继续使用 ngx-translate 17 的 `TranslateModule`，因此保留该版本。
- 管理前端冻结安装和生产构建通过，Jest 7 套 16 项通过。首包约 1.06 MB，保留预算和 qrcode CommonJS 告警。
- 示例前端同步 Angular 22.3.0、TypeScript 6.0.3、pnpm 10.33.2 和 OIDC 客户端 22.0.3，保留 ngx-translate 17 和 Zone.js 变更检测。生产构建不下载远程字体，浏览器继续使用原有字体链接。冻结安装及生产构建通过，未执行连接实际 IAM 的浏览器登录。

- 2026-12-01：同步 MiniApi OpenAPI 类型名和 operationId 规则，更新 S3 与 MiniExcel 版本并为 31 个业务资源键增加模块前缀。dotnet build IAM.slnx 通过。前端模块与运行时验证独立记录。

- 管理后台页面拆分到独立懒加载模块，保留现有 URL。共享组件位于 modules/share。pnpm build、双语键集合检查和后端格式检查通过。未执行数据库集成或 Native AOT 发布。

- 前端模块翻译边界、菜单键及中英文键一致性检查通过。

## 2026-12-15 模块收敛

- [x] SC-001 移除附属项目、实体、DTO、端点、序列化和缓存注册，以及管理端菜单、权限种子、服务和翻译。当前单一 Init 基线只创建保留的业务表。
- 旧的增量升级和归档逻辑已随迁移重建移除。旧库不能直接套用当前 Init。
- ApiService 的 dotnet build 和 linux-x64 Native AOT 发布、启动通过，HybridCache 仍有裁剪和 AOT 告警。原生产物 OpenAPI 88 条路径，无旧契约，旧路径 GET 404、POST 405，行为与未知路径一致。IAM 用户筛选仍要求身份认证。
- WebApp 的 node scripts/check-module-i18n.js、pnpm build 和 Jest 9 套 25 项通过。

### 2026-12-24 类型拆分
- [x] 拆分终结点及其他手写多类型文件，复核注册清单、构建与 AOT 发布。
- 25 个多类型文件拆为 94 个独立文件，含 12 个终结点类。Roslyn 复查仓库 349 个 C# 文件，无多类型声明。OAuthConst 内的常量类和 RestEndpointBase.ApiResult<T> 提至各自命名空间，直接引用旧嵌套类型的外部程序集需调整并重编译。
- dotnet build IAM.slnx --no-restore 和单独构建 Perigon.AspNetCore.SourceGeneration 通过。19 个终结点组生成注册文件哈希与拆分前一致。dotnet publish src/Services/ApiService -c Release -r win-x64 --self-contained true 通过，保留实体 CS8618 和 HybridCache IL2026、IL3053、IL2104 警告。
- Windows 原生产物配合隔离 PostgreSQL 验证管理员登录、9 组分页查询、授权查询及 TestApiErrorLanguages.ps1 的 64 项用例通过。未执行 Linux 原生发布。
