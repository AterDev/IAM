# 项目 Agent 指引与技能一致性

## 需求与验收

- REQ-001：根 AGENTS.md 描述的运行时、依赖版本、目录和文档入口应与当前 dev 分支一致。
- REQ-002：仓库技能只描述当前 IAM 项目的模块、API、迁移、前端和测试方式；技能引用及本地路径应可解析。
- REQ-003：测试说明反映当前受版本控制的测试项目与框架；不得将保留的测试包误报为已配置的测试套件。

## 场景

- SC-001：对照解决方案、项目文件、包版本清单和前端 package.json，核对版本和路径。
- SC-002：检查 AGENTS.md 指向的本地技能、技能 Markdown 相对链接和常用命令路径。
- SC-003：确认文档修正不修改依赖、运行时代码或产品行为。

## 设计影响

- 仅修正 AGENTS.md 与 .agents/skills 中的仓库指导；当前活动迭代目录为 V1。
- 当前配置以仓库文件为准：Aspire 17.0.0、Angular 22.3.0、Perigon.PostgreSQL 0.4.3、.NET SDK 11.0.100。
- 当前 dev 没有受 Git 跟踪的 .NET 测试项目；Admin WebApp 使用 Jest。TUnit 与 Aspire.Hosting.Testing 版本保留在中央包清单中，供未来重写测试时使用。
- 不改变包版本或产品代码；Native AOT 影响为 not-affected。
