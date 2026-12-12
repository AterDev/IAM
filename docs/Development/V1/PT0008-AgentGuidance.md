# PT0008 Agent 指引与技能校准

- 迭代：V1
- 来源 PD：[PD0008](../../UserStory/V1/PD0008-AgentGuidance.md)
- 目标：让根规则和仓库技能与 dev 分支实际结构、依赖和测试状态一致
- 总状态：done
- 进度：2/2

## Plan

- 影响范围：AGENTS.md 与 .agents/skills 下的 IAM、Perigon、AOT、测试、Angular、文档和交付指导。
- 不改动业务实现、公开契约、依赖版本或 CI；Native AOT 影响为 not-affected。
- 验证：检查 Git 跟踪路径和版本来源；逐项验证根规则技能引用、技能 Markdown 相对链接及文档路径；运行 git diff --check。

## Tasks

- [x] TASK-001 [REQ-001] 修正 AGENTS.md 的版本、项目目录、文档目录与技能路由
  - Done when: 关键版本和目录有当前仓库证据，所有仓库本地技能链接均存在。
  - Verify: 对照 Directory.Packages.props、项目文件、package.json、IAM.slnx 和 Git 跟踪文件。
- [x] TASK-002 [REQ-002, REQ-003, SC-002] 修正仓库技能中过时的 MiniApi、测试和路径约定
  - Done when: 当前指引不再将 TUnit 描述为正在使用的测试框架，错误路径与失效脚本已清除，内部 Markdown 链接均有效。
  - Verify: PowerShell Markdown 相对链接检查；rg 检查过时标记与路径；git diff --check。

## 实现记录

### 2026-12-12 — TASK-001/TASK-002 / 校准仓库指导

- Status: done
- Implementation: 以 dev HEAD 07d5c06 的受跟踪文件为准；根规则和 Perigon、AOT、测试、Angular、docs、delivery-loop 技能改为 IAM 当前结构。记录当前版本与测试状态，不改依赖。
- Code evidence: AGENTS.md；.agents/skills/；对应 PD 与 PT。
- Verification:
  - 当前分支版本、路径及技能清单核对 — passed。
  - 仓库内技能链接和 Markdown 相对路径检查 — passed。
  - git diff --check — passed。
- AOT evidence: not-affected；仅指导文档变更。
- Remaining: 无。
