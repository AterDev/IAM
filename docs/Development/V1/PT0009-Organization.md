# PT0009 组织结构与用户批量管理

V1 · [PD0009](../../UserStory/V1/PD0009-Organization.md) · in-progress · 1/7

目标是扩展已有组织模块，补齐用户筛选及成员、角色批量变更。外部同步与组织授权另行规划。实施前确认 PD 中的选择范围、批量限额及主组织移出规则。

## 任务与验证

- [ ] TASK-001 [REQ-002、REQ-011 / SC-002、SC-011] 无前置。在 src/Definition/Entity 与 EntityFramework 调整树接口、名称、外部标识、关联唯一性及迁移。验证新库和存量升级，覆盖多个 null、重复标识、超长名称、重复关系和 IsPrimary 保留，检查无第二张成员表。
- [ ] TASK-002 [REQ-001、REQ-002、REQ-003、REQ-004 / SC-001、SC-002、SC-003、SC-004] 依赖 001。在 IAMMod/Managers/OrganizationManager 与 OrganizationDtos 完成树查询和写入约束。验证升根、整树移动、并发互移、重名、非空删除及失败回滚。
- [ ] TASK-003 [REQ-001、REQ-005 / SC-001、SC-005] 依赖 002。扩展 UserFilterDto、UserManager 和 Users/filter。用多重归属样本核对直属、子树、关键词组合、总数、分页与旧请求。
- [ ] TASK-004 [REQ-006、REQ-007、REQ-008、REQ-009、REQ-010 / SC-006、SC-007、SC-008、SC-009、SC-010] 依赖 003。在 ManagementEndpoints、UserDtos 和相关 Manager 实现四项增量写入。验证权限、幂等、并发、整批回滚、审计及旧接口兼容。核对 JSON 源生成、RDG 与 OpenAPI，运行 `dotnet build src/Services/ApiService`。
- [ ] TASK-005 [REQ-001 至 REQ-010 / SC-001 至 SC-010] 依赖 004。更新生成客户端及所有调用方，在 WebApp 的 organization 和 user/list 完成树选、移动、成员分页、批量确认和多语言。运行 `pnpm test --runInBand`、`pnpm build`，验证键盘、窄屏、翻页清选、搜索第 101 位用户、失败重试及锁定操作回归。
- [ ] TASK-006 [REQ-001 至 REQ-011 / SC-001 至 SC-011] 依赖 005。逐场景联调，在 Linux 发布环境运行 `dotnet publish src/Services/ApiService -c Release -r linux-x64`，检查 AOT/Trim 警告并启动产物验证迁移、树、筛选、四项写入及拒绝路径。按 PD 演练服务端先行发布和前端先行回退。

## 记录

- [x] TASK-007 [REQ-001 至 REQ-003] 独立修复组织可选筛选，移除父 ID 的显式 Value 读取，验证 Native AOT 下的查询、建树与移动。

2026-12-21 TASK-007。旧 linux-x64 原生产物仅传 parentId 时，WhereNotNull 收到非空布尔值，Name.Contains(null) 触发 UnsupportedQueryExpressionException 和 500。改为传递可选值。组织新增、移动和祖先遍历使用 Guid 模式匹配，原 Value 取值在普通 C# 中，AD 同步查询未使用 Value。

`dotnet build src/Services/ApiService --no-restore -v:q` 0 警告 0 错误。WSLC SDK 中 `dotnet publish src/Services/ApiService -c Release -r linux-x64 --self-contained true -p:PublishAot=true --no-restore -o /out/result` 通过，仅保留既有 HybridCache IL2026、IL3053、IL2104 分析告警。隔离 PostgreSQL 18 和内存缓存下运行原生产物，临时脚本 `node .artifacts/org-full.cjs` 验证空筛选、显式 null、名称、父 ID、层级 0、组合条件、根树和子树、重名、循环、无效上级、跨层移动及后代路径。未改协议及数据库，无需迁移。原计划 TASK-001 至 TASK-006 单独跟踪。

2026-12-15 完成设计与现状核对。已识别成员回显缺失、候选人仅取首页、角色全量覆盖风险。仅修改文档，对当前 AOT 无影响。上述实现、迁移、构建和运行验证均未执行。下一步为确认默认规则后执行 TASK-001。


2026-12-22 · PD0018 / PT0018 已覆盖组织树对齐及折叠、直属筛选、多用户多角色追加。批量添加允许同时选择多个角色。包含下级、批量移除角色等原计划未覆盖部分继续跟踪。
