# niltor · 2026-12 · V1

## 2026-12-22 权限新增弹窗客户端回显

[PD0007](../../UserStory/V1/PD0007-AdminNavigation.md) · [PT0007](../V1/PT0007-AdminNavigation.md) · implemented · 4/4

2026-12-22 完成 TASK-004。`PermissionListComponent` 将 `clientId` 改为 signal，新增弹窗的客户端 ID 和标签统一取当前 `selectedClient`，修复固定显示第一项的问题。修复前权限列表 Jest 失败，修复后 `pnpm exec jest --runInBand permission/list/list.spec.ts` 1/1 通过，`pnpm exec ng build --configuration development` 通过。未浏览器实测，仅前端变更，无 Native AOT 影响。

## 2026-12-21 UserInfo 字段调整

[PD0017](../../UserStory/V1/PD0017-UserInfo.md) · [PT0017](../V1/PT0017-UserInfo.md) · implemented · 2/2

精简 UserInfo，按 profile 和 email 返回企业资料。已同步发现文档、OpenAPI 和管理台客户端。Linux Native AOT 发布、四种授权范围及匿名请求验证、Angular 构建和 43 项测试通过。保留 HybridCache 告警。

## 2026-12-15 Windows AD 域登录

[PD0010](../../UserStory/V1/PD0010-ActiveDirectory.md) · [PT0010](../V1/PT0010-ActiveDirectory.md) · in-progress · 9/10

2026-12-21 完成 TASK-010，补充 AD 域登录的 Linux 镜像要求和检查命令。已核对基础镜像、文档链接及差异格式，无 AOT 变更。TASK-007 待最终镜像和真实域复验。

用户确认原两个入口均可在实际域登录。已收敛为 Microsoft 单入口，新增 EnableTLS 与显示名、描述迁移及同步。ApiService、WebApp 构建及 WSLC Linux Native AOT 发布通过。模拟目录验证默认 636、明文 389、错误码 49 不重试、证书失败不降级及跨模式复用账号。HybridCache 仍有 AOT/Trim 告警。TASK-007 待新配置在真实域和最终部署镜像复验。

## 2026-12-15 组织结构与用户批量管理

[PD0009](../../UserStory/V1/PD0009-Organization.md) · [PT0009](../V1/PT0009-Organization.md) · planned · 0/6

已核对组织、用户和角色实现，补充设计、验收场景及开发计划，同步功能清单与总体设计。仅文档变更，当前无 AOT 影响，未执行构建、迁移或运行验证。设计无阻塞，实施前确认批量范围和主组织移出规则，下一项为 TASK-001。

## 2026-12-15 客户端授权策略与 LDAP 提示词

[PD0011](../../UserStory/V1/PD0011-AuthorizationPolicy.md) · [PT0011](../V1/PT0011-AuthorizationPolicy.md) · implemented · 6/6

2026-12-21 TASK-006 普通同意按有效期跨登录复用，保留撤销和退出通知。后端构建、Linux Native AOT 发布及隔离库 HTTP 验证通过。保留 HybridCache 告警，详见 PT0011。同步 [PT0007](../V1/PT0007-AdminNavigation.md) 3/3，修正权限类型翻译，前端构建及 38 项测试通过，无前端 AOT 影响。

全局策略与客户端逐项继承已接入同意、签发及登录会话。后端、前端构建及 Jest 25 项通过。WSLC Linux Native AOT 联调通过权限、读写、PKCE、刷新和会话期限检查。保留 HybridCache 告警，未实测 MFA 和浏览器点击。另整理 [Microsoft LDAP 提示词](../V1/Microsoft-LDAP.md)，该文档无运行时改动。

## 2026-12-15 移除暂不需要的附属模块

删除附属模块的实体、模型、接口和管理页面，并清理独立设计文档及历史索引中的相关说明。IAM 用户、组织、角色、OAuth、会话和 AD 登录能力保留。文档检索确认 `docs` 和根 `AGENTS.md` 无残留附属模块名称，API 构建、Linux Native AOT 发布及隔离运行、迁移归档和回滚、WebApp 构建与 25 项测试通过，保留 HybridCache 告警。详见 [PT0003](../V1/PT0003-MiniApiFoundation.md)。

## 2026-12-15 重建 Init

[PD0004](../../UserStory/V1/PD0004-DataInitializationRefactor.md) · [PT0004](../V1/PT0004-DataInitializationRefactor.md) · done

已生成单一 Init 和快照，默认授权策略由模块初始化。SQL 空库执行、API 构建、Linux Native AOT 空库启动和二次启动通过。保留 HybridCache 分析告警。当前模型与旧快照的九个复合索引差异已记录，旧库需单独处理。

## 2026-12-17 PT0012 管理台同源登录与内网 HTTP

- [PD0012](../../UserStory/V1/PD0012-AdminWebHttpLogin.md) 与 [PT0012](../V1/PT0012-AdminWebHttpLogin.md) 记录管理台首次相对路径登记、可信地址校验、HTTP S256 兼容、开发代理、静态登录页及 wwwroot 部署。
- 两份代码均通过 ApiService 和 AppHost 构建、前端构建及 26 项 Jest 测试。使用临时 PostgreSQL 和 Edge 验证 HTTP 登录、换码、注销、非法回调拒绝与重启保留配置。主仓库完成 Linux x64 Native AOT 发布与容器登录验证，保留 HybridCache 分析警告。
- 未修改线上部署及数据库。存量客户端不迁移，部署时需核对 Issuer 和已有回调配置。

- 2026-12-17 V1 [PT0005](../V1/PT0005-ReactAspNetCrossSiteSso.md) / PD0005 TASK-004（4/4）补充 React SPA 与 MVC API 接入提示词。核对示例、JSON 和差异格式，仅文档，无 AOT 影响，未运行联调。
- 2026-12-17 V1 PD0005 / PT0005 TASK-005（5/5）合并 API 接入说明，补充三种 SPA 框架配置表，独立保留 FastAPI + Jinja2。文档结构、JSON 与本地链接检查通过，无 AOT 影响。
- 2026-12-17 V1 PD0005 / PT0005 TASK-006（6/6）补充后台登记步骤、参数对照与排查。核对表单和令牌签发代码，文档静态检查通过，无 AOT 影响。

- 2026-12-17 V1 [PT0013](../V1/PT0013-ApiErrors.md) / PD0013 接口错误提示（实现 4/4）。补充业务拒绝原因、中英文资源、空错误响应及管理台展示。API 构建、Jest 32 项、Angular 开发构建、中间件 22 例和 Windows AOT 14 次请求通过。HybridCache 存在裁剪和 AOT 警告，Linux 跨系统发布受阻，未联调真实数据库。
- 2026-12-18 V1 [PT0013](../V1/PT0013-ApiErrors.md) / PD0013 SC5（5/5）统一 IAM API 中英文错误和管理台语言请求头。API 与 Angular 构建、Jest 33 项、Windows Native AOT 双语 56 项及两次 500 验证通过。HybridCache 警告保留，未联调真实数据库或复验 Linux AOT。
- 2026-12-18 [PT0014](../V1/PT0014-ClientConfigurationCopy.md) 同步客户端配置复制及手动回退。修复静态词典加载时的循环依赖。生产构建、37 项 Jest 与 Edge 模拟 HTTP 接口及剪贴板验证通过。仅前端变更，无 Native AOT 影响。

## 2026-12-22 管理台与应用授权

[PD0018](../../UserStory/V1/PD0018-AccessManagement.md) · [PT0018](../V1/PT0018-AccessManagement.md) · done 4/4

完成用户角色和直属组织组合筛选、角色批量追加和编辑、详情、角色检索、客户端列表和组织树修复。新增用户令牌角色数组、UserInfo 角色组织及分应用权限。WebApp Jest 48/48、生产构建、Edge 模拟交互、ApiService 构建与 win-x64 Native AOT 发布通过。修复原生组织筛选 500 后，独立 PostgreSQL 18 联调通过。保留 HybridCache 分析警告，未发布 Linux 产物。

2026-12-22 · PT0018 TASK-005 · done 5/5。usage.md 第 5 章补充 JWT、UserInfo、应用权限对接示例。校对契约及 JSON 样例，仅文档，无 AOT 影响。
