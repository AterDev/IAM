# niltor · 2026-12 · V1

## 2026-12-22 权限新增弹窗客户端回显

[PD0007](../../UserStory/V1/PD0007-AdminNavigation.md) · [PT0007](../V1/PT0007-AdminNavigation.md) · implemented · 4/4

2026-12-22 完成 TASK-004。`PermissionListComponent` 将 `clientId` 改为 signal，新增弹窗的客户端 ID 和标签统一取当前 `selectedClient`，修复固定显示第一项的问题。修复前权限列表 Jest 失败，修复后 `pnpm exec jest --runInBand permission/list/list.spec.ts` 1/1 通过，`pnpm exec ng build --configuration development` 通过。未浏览器实测，仅前端变更，无 Native AOT 影响。

## 2026-12-21 UserInfo 字段调整

[PD0017](../../UserStory/V1/PD0017-UserInfo.md) · [PT0017](../V1/PT0017-UserInfo.md) · implemented · 2/2

精简 UserInfo，按 profile 和 email 返回企业资料。已同步发现文档、OpenAPI 和管理台客户端。Linux Native AOT 发布、四种授权范围及匿名请求验证、Angular 构建和 43 项测试通过。保留 HybridCache 告警。

## 2026-12-21 网站设置

[PD0016](../../UserStory/V1/PD0016-WebsiteSettings.md) · [PT0016](../V1/PT0016-WebsiteSettings.md) · implemented · 4/4

2026-12-22 TASK-004 已将网站配置表、职位和组织关系来源合入唯一 Init。菜单及网站默认配置统一在首次启动初始化。编译、Linux Native AOT 发布、生产配置空库首启和重启验证通过。保留既有 HybridCache 告警，无旧库升级逻辑。

新增网站设置和 SysConfigs 分类存储，登录退出页使用企业品牌，登录提示显示注册客户端名称。旧库升级、新库初始化、权限和 Edge 登录退出流程验证通过。Angular 构建、43 项测试及 Linux Native AOT 发布与运行通过。保留 HybridCache 告警，真实 AD、MFA 和迁移回滚未实测。

## 2026-12-15 Windows AD 域登录

[PD0010](../../UserStory/V1/PD0010-ActiveDirectory.md) · [PT0010](../V1/PT0010-ActiveDirectory.md) · in-progress · 11/12

2026-12-21 完成 TASK-011、012。AD 登录按别名和工号同步用户名，更新职位和直属 OU，保留手工关系。迁移、前后端构建、43 项测试、Linux Native AOT 发布和回环模拟目录实测通过。保留既有 HybridCache 告警，待真实域复验。

2026-12-21 完成 TASK-010，补充 AD 域登录的 Linux 镜像要求和检查命令。已核对基础镜像、文档链接及差异格式，无 AOT 变更。TASK-007 待最终镜像和真实域复验。

用户确认原两个入口均可在实际域登录。已收敛为 Microsoft 单入口，新增 EnableTLS 与显示名、描述迁移及同步。ApiService、WebApp 构建及 WSLC Linux Native AOT 发布通过。模拟目录验证默认 636、明文 389、错误码 49 不重试、证书失败不降级及跨模式复用账号。HybridCache 仍有 AOT/Trim 告警。TASK-007 待新配置在真实域和最终部署镜像复验。

## 2026-12-15 组织结构与用户批量管理

[PD0009](../../UserStory/V1/PD0009-Organization.md) · [PT0009](../V1/PT0009-Organization.md) · in-progress · 1/7

2026-12-21 完成 TASK-007。修复可选组织筛选返回 500，消除显式 ParentId.Value。构建、Linux Native AOT 发布和隔离库原生 HTTP 回归通过，保留既有 HybridCache 分析告警。原计划 6 项仍待实施。

2026-12-15 设计记录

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

## 2026-12-21 IAM 登出与跨域一致性

[PD0015](../../UserStory/V1/PD0015-LogoutAndCorsConsistency.md) · [PT0015](../V1/PT0015-LogoutAndCorsConsistency.md) · in-progress · 7/7 实现，运行验收待补

计划覆盖企业内网默认 CORS、登出后旧 access token 失效、OIDC localStorage 共享、刷新同页单飞与跨标签页 `navigator.locks` 串行、显式 `client_id` 登出参数、移除 SSO 登出时本地 `/SystemUser/logout/{id}` 调用，以及用户令牌/授权码的 `sid` 绑定。后端已改为每次按 `userId + sid` 查询活跃会话，活动时间最多每 5 分钟同步，删除会话校验缓存和缓存序列化注册；无 `sid` 的用户凭据被拒绝，仅显式客户端凭据和设备流豁免，旧无标记设备令牌需重新授权。`scripts/TestSso.cjs` 已增加 IAM 直连 200/401 断言。管理台和 Angular 示例共用各自同源的 localStorage，刷新采用同页单飞和 Web Locks，获锁后重新读取令牌。示例在 401 后最多重试一次，登出通过 customParamsEndSessionRequest 显式传 client_id。管理台已带 client_id，两端均未发现调用 /SystemUser/logout/{id}。ApiService Release、管理台和示例构建通过，管理台 Jest 12 套 38 项通过。临时策略测试通过。SSO 脚本缺测试环境变量且本机目标服务未启动，Windows 无法跨系统发布 linux-x64 Native AOT。

## 2026-12-22 管理台与应用授权

[PD0018](../../UserStory/V1/PD0018-AccessManagement.md) · [PT0018](../V1/PT0018-AccessManagement.md) · done 4/4

完成用户角色和直属组织组合筛选、角色批量追加和编辑、详情、角色检索、客户端列表和组织树修复。新增用户令牌角色数组、UserInfo 角色组织及分应用权限。WebApp Jest 48/48、生产构建、Edge 模拟交互、ApiService 构建与 win-x64 Native AOT 发布通过。修复原生组织筛选 500 后，独立 PostgreSQL 18 联调通过。保留 HybridCache 分析警告，未发布 Linux 产物。

2026-12-22 · PT0018 TASK-005 · done 5/5。usage.md 第 5 章补充 JWT、UserInfo、应用权限对接示例。校对契约及 JSON 样例，仅文档，无 AOT 影响。

2026-12-22 · PT0015、PT0016、PT0018 提交复核。ApiService 构建、管理台和 Angular 示例生产构建、Jest 15 套 48 项与 TestSso.cjs 语法检查通过。隔离 PostgreSQL 18 验证 IAM.SELF 受众、撤销会话后三接口 401 和网站设置读写。补充 usage.md，无新增 AOT 影响。

2026-12-23 · PT0018 TASK-006 · done 6/6。统一用户令牌 roles 数组及校验，修正直登缺失签发方。ASP.NET Core JwtBearer 恢复默认声明映射，UserContext 通过 ClaimTypes.Role 读取角色。同步管理台、ASP.NET Core、Angular、FastAPI 示例和 usage.md。两项 Windows Native AOT 发布、两项前端构建、Jest 48 项、FastAPI 模拟 5 项、隔离 PostgreSQL 授权及刷新联调通过。未执行完整 SSO 和 Linux 发布。

2026-12-23 · PT0018 TASK-006 默认声明映射复验通过。UserContext 仅消费 ClaimTypes.Role，示例使用 ClaimTypes.NameIdentifier。两项 win-x64 发布、JwtBearer 映射和隔离数据库授权测试通过。

2026-12-24 · PT0013 SC6 业务异常资源键和管理台重复提示修复。双语资源核对、后端构建、win-x64 AOT 隔离接口 64 项、前端构建及 Jest 50 项通过。现场返回键名未在本机复现。

2026-12-24 · PT0003 拆分 25 个多类型文件，Roslyn 全仓复查通过。19 组终结点注册不变，解决方案、源生成器、win-x64 AOT 发布及隔离接口验证通过。
