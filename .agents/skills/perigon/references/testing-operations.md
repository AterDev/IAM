# IAM 测试、验证与运维

## 基础命令

```powershell
dotnet build IAM.slnx --nologo
dotnet build src/Services/ApiService/ApiService.csproj --nologo
pnpm exec jest --runInBand
pnpm build
```

在 src/ClientApp/WebApp 目录执行前端 Jest 命令。当前 dev 没有受版本控制的 .NET 测试项目；旧 xUnit 工程已移除，TUnit/Aspire.Hosting.Testing 包仅为未来重写保留。若重建 .NET 测试，先查看 csproj 和项目引用，不要假设测试发现器、过滤语法或 AppHost fixture 已配置。

src/Services/FrontSampleService 的 package.json 声明 ng test，但当前 angular.json 没有 test target，也没有受跟踪的 spec 文件；添加测试配置后再使用该脚本。

AppHost 在 `ASPIRE_ENVIRONMENT=Testing` 时将默认 PostgreSQL 数据库名设为 `IAM_test`。未来增加测试清理逻辑时，仍需从实际连接字符串读取并精确断言目标；不得指向开发或生产数据库。

## 影响矩阵

| 变化 | 最小验证 |
|---|---|
| 纯业务逻辑 | Release build + 相关测试或人工验收 |
| 实体/DbContext | build + 单测 + schema/migration diff；必要时集成测试 + AOT publish |
| Endpoint/请求响应模型 | build + OpenAPI/真实 HTTP JSON + API 集成测试 + AOT publish |
| JSON、反射、依赖、DI、EF 模型 | `native-aot` 完整 publish；必要时运行产物 |
| Angular/生成客户端 | `pnpm build` + 关键页面交互 |
| ServiceDefaults/AppHost | 相关项目 build + Aspire 资源状态和健康检查 |
| 镜像/发布脚本 | 按脚本目标执行 Native AOT publish、镜像构建和目标服务运行检查 |
| 配置/鉴权 | 目标环境配置检查 + 授权失败路径 |

Smoke test 只证明资源启动；业务测试必须断言状态、绑定、JSON、授权和持久化结果。无法运行基础设施或目标架构验证时，明确记录未验证项。

## AOT 与发布

- 使用 `native-aot` 判断变化是否敏感并执行 `linux-x64` 自包含 Native AOT publish。
- 审查 linker/AOT/RDG warning，不抑制未知警告来制造通过。
- 镜像脚本为 `scripts/PublishIAMImage.ps1`；先检查真实参数和目标，不套用其他模板的 Dockerfile 命令。
- Perigon migrations 位于 `src/Definition/EntityFramework/Migrations`；ApiService 的 `DatabaseInitializationWorker` 启动时应用迁移。发布前评估旧版 schema 兼容、备份与回滚策略。

## 上线检查

- Release build、测试、Native AOT publish 和目标镜像运行均已验证。
- JWT、数据库和第三方凭据由 Secret/环境注入；CORS 使用明确白名单。
- OpenAPI、JSON、健康端点、端口、globalization、证书和资源限额已确认。
- 数据库 schema、备份、恢复点和回滚镜像已准备。
- 发布失败停止放量，保存日志和部署描述，不即席破坏生产 schema。
