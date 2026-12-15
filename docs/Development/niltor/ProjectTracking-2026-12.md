# niltor · 2026-12 · V1

## 2026-12-15 Windows AD 域登录

[PD0010](../../UserStory/V1/PD0010-ActiveDirectory.md) · [PT0010](../V1/PT0010-ActiveDirectory.md) · in-progress · 8/9

用户确认原两个入口均可在实际域登录。已收敛为 Microsoft 单入口，新增 EnableTLS 与显示名、描述迁移及同步。ApiService、WebApp 构建及 WSLC Linux Native AOT 发布通过。模拟目录验证默认 636、明文 389、错误码 49 不重试、证书失败不降级及跨模式复用账号。HybridCache 仍有 AOT/Trim 告警。TASK-007 待新配置在真实域和最终部署镜像复验。

## 2026-12-15 组织结构与用户批量管理

[PD0009](../../UserStory/V1/PD0009-Organization.md) · [PT0009](../V1/PT0009-Organization.md) · planned · 0/6

已核对组织、用户和角色实现，补充设计、验收场景及开发计划，同步功能清单与总体设计。仅文档变更，当前无 AOT 影响，未执行构建、迁移或运行验证。设计无阻塞，实施前确认批量范围和主组织移出规则，下一项为 TASK-001。

## 2026-12-15 客户端授权策略与 LDAP 提示词

[PD0011](../../UserStory/V1/PD0011-AuthorizationPolicy.md) · [PT0011](../V1/PT0011-AuthorizationPolicy.md) · implemented · 5/5

全局策略与客户端逐项继承已接入同意、签发及登录会话。后端、前端构建及 Jest 25 项通过。WSLC Linux Native AOT 联调通过权限、读写、PKCE、刷新和会话期限检查。保留 HybridCache 告警，未实测 MFA 和浏览器点击。另整理 [Microsoft LDAP 提示词](../V1/Microsoft-LDAP.md)，该文档无运行时改动。

## 2026-12-15 移除暂不需要的附属模块

删除附属模块的实体、模型、接口和管理页面，并清理独立设计文档及历史索引中的相关说明。IAM 用户、组织、角色、OAuth、会话和 AD 登录能力保留。文档检索确认 `docs` 和根 `AGENTS.md` 无残留附属模块名称，API 构建、Linux Native AOT 发布及隔离运行、迁移归档和回滚、WebApp 构建与 25 项测试通过，保留 HybridCache 告警。详见 [PT0003](../V1/PT0003-MiniApiFoundation.md)。

## 2026-12-15 重建 Init

[PD0004](../../UserStory/V1/PD0004-DataInitializationRefactor.md) · [PT0004](../V1/PT0004-DataInitializationRefactor.md) · done

已生成单一 Init 和快照，默认授权策略由模块初始化。SQL 空库执行、API 构建、Linux Native AOT 空库启动和二次启动通过。保留 HybridCache 分析告警。当前模型与旧快照的九个复合索引差异已记录，旧库需单独处理。
