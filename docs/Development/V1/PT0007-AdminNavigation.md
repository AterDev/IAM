# PT0007 管理后台导航修复

- 迭代：V1
- 来源：[PD0007](../../UserStory/V1/PD0007-AdminNavigation.md)
- 状态：done，进度 3/3

- [x] TASK-001：定位并修复菜单无法显示的原因，保留权限边界（REQ-001，SC-001）。
- [x] TASK-002：完善菜单空状态或加载失败反馈并验证浏览器行为（REQ-002）。

- [x] TASK-003（REQ-003 / SC-003）2026-12-21 三处统一使用 I18N_KEYS.iam.permission.typeOptions。核对中英文三项资源，WebApp 执行 `pnpm i18n:keys`、`pnpm test --runInBand`（38 项）、`pnpm build` 通过，保留包体积和 qrcode 告警。未实测浏览器切换语言。仅前端变更，无 AOT 影响。

## 验证与 AOT

- 根因：首次播种在赋值前插入权限；既有数据库的 53 项权限均为类型 0、无归属，前端菜单过滤结果为空。初始化时仅修复已知的旧菜单类型和归属，不重新分配角色权限。
- `dotnet build src/Services/ApiService/ApiService.csproj --no-restore --nologo -m:1` 通过；`pnpm build`（WebApp）通过，保留包大小与 qrcode CommonJS 警告。
- 在 WebApp 执行 `.\node_modules\.bin\jest.cmd src/app/layout/navigation/navigation.spec.ts --runInBand --no-cache`，3 项通过，覆盖客户端及菜单类型过滤、请求失败和重试。
- 本地旧数据库重启前后调用 `/api/Permissions/user-permissions`：53 项权限中 14 项为菜单且归属 `AdminWebClient`；再次重启后结果不变。浏览器刷新后显示权限配置和 OAuth 配置菜单及链接。
- `dotnet publish src/Services/ApiService/ApiService.csproj -c Release -r win-x64 --self-contained true --nologo -v:q` 通过，保留既有 HybridCache IL2026、IL3053、IL2104 警告；未运行原生产物。新数据库首次播种、无权限账号及前端失败状态尚未在浏览器单独验证。
