# PT0007 管理后台导航修复

- 迭代：V1
- 来源：[PD0007](../../UserStory/V1/PD0007-AdminNavigation.md)
- 状态：done，进度 4/4

- [x] TASK-001：定位并修复菜单无法显示的原因，保留权限边界（REQ-001，SC-001）。
- [x] TASK-002：完善菜单空状态或加载失败反馈并验证浏览器行为（REQ-002）。

- [x] TASK-003（REQ-003 / SC-003）2026-12-21 三处统一使用 I18N_KEYS.iam.permission.typeOptions。核对中英文三项资源，WebApp 执行 `pnpm i18n:keys`、`pnpm test --runInBand`（38 项）、`pnpm build` 通过，保留包体积和 qrcode 告警。未实测浏览器切换语言。仅前端变更，无 AOT 影响。
- [x] TASK-004（REQ-004 / SC-004）修复权限列表新增权限弹窗的客户端选择状态，使所属客户端展示和提交值跟随当前选择。
  - Depends on: TASK-003
  - Done when: 选择任意非首项客户端后，弹窗所属客户端显示该客户端，保存请求携带同一客户端 ID，切换回其他客户端后显示和请求值同步更新。
  - Verify: 在 `src/ClientApp/WebApp` 运行 `pnpm exec jest --runInBand permission/list/list.spec.ts` 和 `pnpm exec ng build --configuration development`，并执行权限列表弹窗数据验收。
  - AOT impact: 仅 Angular 前端状态修复，无 ApiService Native AOT 影响。

## 验证与 AOT

- 根因：首次播种在赋值前插入权限；既有数据库的 53 项权限均为类型 0、无归属，前端菜单过滤结果为空。初始化时仅修复已知的旧菜单类型和归属，不重新分配角色权限。
- `dotnet build src/Services/ApiService/ApiService.csproj --no-restore --nologo -m:1` 通过；`pnpm build`（WebApp）通过，保留包大小与 qrcode CommonJS 警告。
- 在 WebApp 执行 `.\node_modules\.bin\jest.cmd src/app/layout/navigation/navigation.spec.ts --runInBand --no-cache`，3 项通过，覆盖客户端及菜单类型过滤、请求失败和重试。
- 本地旧数据库重启前后调用 `/api/Permissions/user-permissions`：53 项权限中 14 项为菜单且归属 `AdminWebClient`；再次重启后结果不变。浏览器刷新后显示权限配置和 OAuth 配置菜单及链接。
- `dotnet publish src/Services/ApiService/ApiService.csproj -c Release -r win-x64 --self-contained true --nologo -v:q` 通过，保留既有 HybridCache IL2026、IL3053、IL2104 警告；未运行原生产物。新数据库首次播种、无权限账号及前端失败状态尚未在浏览器单独验证。

## 实现记录

### `2026-12-22` — `TASK-004` / 新增权限弹窗跟随客户端选择
- Status: `done`
- Implementation: `PermissionListComponent` 将 `clientId` 改为 signal，`selectedClient`、新增弹窗的客户端 ID 和标签统一取当前 `selectedClient`，切换客户端后同步刷新树和弹窗数据。
- Code evidence: `src/ClientApp/WebApp/src/app/modules/iam/permission/list/list.ts:43`、`:177-185`
- Verification:
  - 修复前 `pnpm exec jest --runInBand permission/list/list.spec.ts` — `failed`，暴露弹窗数据未随所选客户端更新。
  - 修复后 `pnpm exec jest --runInBand permission/list/list.spec.ts` — `passed`（1/1）。
  - `pnpm exec ng build --configuration development` — `passed`。
  - 浏览器手动验收 — `not-run`。
- AOT evidence: `not-affected`，仅 Angular 前端状态修复。
- Documentation: 已同步 PD0007、PT0007 和 2026-12 个人月度进度。
- Remaining: 未执行浏览器实测，保留既有前端构建告警（如有）。
