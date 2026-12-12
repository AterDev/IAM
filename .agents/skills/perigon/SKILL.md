---
name: perigon
description: IAM 仓库的 Perigon 开发入口。用于 Minimal API Endpoint、业务模块、Manager、模型、Angular 客户端、Native AOT、Perigon 工具和发布验证。
---

# Perigon

当前仓库是基于 ASP.NET Core Minimal API、Perigon.PostgreSQL 和 Native AOT 的 IAM 项目。业务代码位于 `src/Modules/IAMMod` 与 `src/Modules/UserCenterMod`，HTTP Endpoint 位于 `src/Services/ApiService/Endpoints`。以当前仓库代码、配置和工具实时帮助为准；不要套用其他 Perigon 模板的 Controller、后台服务或多数据库约定。

## 核心原则

- 追求通用、简捷、灵活：优先官方和主流技术，避免为设计模式而设计、过度抽象、过度封装第三方库。
- Perigon 提供 PostgreSQL、源码生成和本地工具；构建与发布使用 `dotnet`，Angular 使用 pnpm，分布式编排使用 Aspire。
- 先生成骨架，再审查业务语义。生成结果必须检查 endpoint 静态绑定、请求/响应边界、授权、查询规模、OpenAPI 契约和 AOT/Trim 兼容，不能把生成成功当作完成。
- 先复用 `src/Perigon`、`src/Definition/Share`、`src/Definition/ServiceDefaults` 与现有模块能力，再增加新的封装或依赖。
- 变更后按影响面验证；涉及 endpoint、JSON、反射、依赖、数据库、鉴权或发布时，必须执行 AOT 和对应专项检查。

## 当前项目边界

- 业务逻辑和 DTO 位于 `src/Modules/IAMMod` 与 `src/Modules/UserCenterMod`；ApiService 的 `Endpoints` 负责 HTTP 接口。
- Entity Framework migrations 位于 `src/Definition/EntityFramework/Migrations`；ApiService 启动时由 `DatabaseInitializationWorker` 执行迁移，再调用模块初始化入口。
- Endpoint group 继承 `RestEndpointBase` 并声明静态 `MapEndpoints`；Manager、模块初始化委托与 Endpoint 注册由源码生成器连接。
- 不要假设其他 Perigon 模板的 Controller、多数据库或宿主边界适用于当前 IAM 项目。
- 新增能力必须检查 Request Delegate Generator、AOT、Trim、反射、依赖和序列化兼容性。

## Reference routing

| 任务 | 必读 reference |
|---|---|
| CLI、MCP、Studio、代码生成、模块安装/打包 | [references/perigon-cli.md](references/perigon-cli.md) |
| 选择模板、理解目录、服务注入、配置与 AppHost 边界 | [references/architecture.md](references/architecture.md) |
| 实体、DbContext、模型、Manager、Endpoint、缓存/日志/鉴权 | [references/backend.md](references/backend.md) |
| IAM 业务模块、模块注册与扩展边界 | [references/module.md](references/module.md) |
| Angular 页面、菜单、i18n 与生成客户端 | [references/angular.md](references/angular.md) |
| 清理、迁移、OpenAPI、菜单和镜像脚本 | [references/scripts.md](references/scripts.md) |
| 单元/集成测试、验证矩阵、发布与生产检查 | [references/testing-operations.md](references/testing-operations.md) |

只读取当前任务需要的 reference。涉及 Aspire 生命周期、资源、日志或部署时使用环境中可用的 Aspire skill；涉及测试时读取 `test`；涉及 endpoint、JSON、反射、依赖或发布时读取 `native-aot`。

## 默认工作流

1. 识别受影响的 Endpoint/Manager/Model/Service、数据与授权边界，以及 AOT 影响。
2. 检查现有实现和 Perigon 实时帮助；可生成的骨架优先由 CLI/MCP 生成。
3. 按 Minimal API 架构边界补齐业务代码，并审查静态绑定、公开契约和所有生成内容。
4. 若实体或公开接口变化，依次处理迁移/OpenAPI/客户端，不跳过契约同步。
5. 运行最小充分验证；AOT-sensitive 变更依据仓库规则与任务验收执行 Native AOT publish 和必要的运行验证，并报告任何未执行项。
6. 任何 AI coding 后使用 `docs` 和 `delivery-loop` 同步当前 PT 的实现结果、验证/AOT 证据、当前个人月度进度和受影响 PD；文档未同步不属于完成。

## 后台任务与初始化

- 模块提供可调用的执行方法。实际发布的宿主实现并注册后台任务，负责调度、日志和取消。数据库种子数据统一在模块根目录 `InitModule.cs` 的 `InitModule` 静态类中定义，种子方法接收现有 DbContext 与 CancellationToken，宿主在数据库结构就绪后调用。
