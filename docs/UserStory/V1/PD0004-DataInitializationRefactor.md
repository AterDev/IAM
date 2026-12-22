# PD0004 数据初始化与迁移编排重构

- REQ-001：各模块在模块根目录提供 `InitModule.cs`，由模块自己定义数据初始化方法，宿主不感知具体种子实现。
- REQ-002：`ApiService` 在数据库结构就绪后统一执行迁移和所有模块初始化，删除独立 `MigrationService` 资源与项目。
- REQ-003：`Perigon.PostgreSQL` 运行时包与 `perigon.postgresql.tools` 升级到 NuGet 最新稳定版 `0.4.3`。
- REQ-004：筛选接口使用 Endpoint 提供，筛选参数通过 POST JSON body 绑定，不再使用 GET query 与 `FilterQuery` 补齐逻辑。
- REQ-005：清理运行时反射、程序集扫描与动态 JSON 回退等影响 Native AOT 的代码；枚举描述信息使用构建期生成的 `.xml` 元数据，不在运行时反射枚举字段。
- SC-001：解决方案构建通过；`dotnet tool restore` 后迁移列表可读取；`ApiService` Native AOT 发布通过。
- SC-002：AppHost、解决方案和部署文档中不再引用 `MigrationService`；ApiService 启动时执行迁移与模块初始化。
- SC-003：筛选接口在 OpenAPI 中表现为 POST + JSON body，前端服务同步使用 POST 调用。
- SC-004：发布产物包含枚举 XML，原生进程可启动并返回健康端点与带枚举常量的 OpenAPI 文档。

## 初始迁移基线

2026-12-15 重建为唯一迁移 `20261215084700229_Init`，适用于空库。标准版将网站配置表、职位和 AD 成员来源字段合入该基线。首次启动时，网站配置和菜单随管理员与客户端一起写入。已有数据库即使记录相同的 Init ID，也可能缺少新增结构，不能依靠重新启动完成旧库升级。业务种子由 IAMMod.InitModule 在事务锁中写入，授权策略只在缺失时新增，不随已有签名密钥跳过，也不覆盖已保存值。
