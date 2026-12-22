# PT0016 网站设置

V1 · [PD0016](../../UserStory/V1/PD0016-WebsiteSettings.md) · implemented · 4/4

- [x] TASK-001 / REQ-001 菜单、权限补齐、页面、翻译和前端验证。
- [x] TASK-002 / REQ-002 配置分类、管理接口、授权和 Native AOT 验证。
- [x] TASK-003 / REQ-003 登录退出品牌及注册客户端名称，验证默认、失败和回跳。
- [x] TASK-004 / REQ-004 合并标准版 Init 基线，验证空库和重启。

## 2026-12-22 标准发布基线

在临时项目用 Perigon 重建空库模型，核对快照一致，沿用 20261215084700229_Init 标识。SysConfigs 和唯一索引、Users.Position、OrganizationUsers.IsAdSynced 合入 Init。移除两份增量迁移及升级补菜单分支。首次初始化事务写入 website 配置，标准权限目录一次性写入菜单和管理员授权。仅支持空库初始化，不作为旧库升级脚本。

- `pwsh ./scripts/Migrations.ps1 List` 仅列出 Init。`dotnet build src/Services/ApiService --no-restore -v:q` 0 警告、0 错误。
- WSLC SDK 执行 `dotnet publish src/Services/ApiService -c Release -r linux-x64 --self-contained true -p:PublishAot=true --no-restore -o /out/result` 通过。保留 HybridCache IL2026、IL3053、IL2104 告警。
- 隔离 PostgreSQL 18 空库，Production 环境、内存缓存启动原生产物。临时 `node .artifacts/standard-publish/check.cjs` 验证默认管理员通过 PKCE 登录、取得两个菜单、读取空配置并保存品牌。重启后追加 restart 参数复验，设置不变。SQL 核对配置和签名密钥各一条，两菜单各一条且各关联两个管理员角色，职位和组织来源列存在。未执行破坏性回滚。

## 2026-12-21 实现与验证

- PermissionSeedCatalog 与 InitModule 为 AdminWebClient 添加 customize、website-settings。两项菜单现随标准权限目录初始化。AuthService 兼容短角色名和 ASP.NET 角色声明 URI。网站设置支持中英文、预览、图片加载失败提示、读取重试与保存。
- SysConfigManager 使用源生成 JSON 和分类唯一索引。SysConfigEndpoints 对管理读写使用 AdminUser 策略，匿名路由只返回公开品牌。BrowserEndpoints 复用已校验授权请求，在登录和失败回显时使用 DisplayName。
- 早期增量迁移验证已由 TASK-004 的标准空库验证取代。未执行破坏性 Down。
- `dotnet build src/Services/ApiService --no-restore -v:q` 通过。WSLC SDK 中执行 `dotnet publish src/Services/ApiService -c Release -r linux-x64 --self-contained true -p:PublishAot=true --no-restore -o /out/result` 通过，仍有 HybridCache IL2026、IL3053、IL2104。原生产物导出 OpenAPI，确认三个路由。
- WebApp 下 `pnpm i18n:keys`、`pnpm test --runInBand`（13 套 43 项）、`pnpm build` 通过，保留既有包体积和 qrcode 告警。
- 临时脚本 `node .artifacts/site.cjs` 验证读写、重置、无效输入、401/403/404。核对配置更新审计。Edge 运行 `node .artifacts/site-ui.cjs`、`node .artifacts/site-user.cjs`，验证管理员菜单保存、有效和损坏图片预览、登录与失败回显、未知客户端、退出确认与成功、登录落地页、普通用户菜单隐藏及路由拦截。未实测真实 AD 和 MFA 挑战。

2026-12-22 复核。独立 PostgreSQL 18 空库启动通过，临时脚本 node iam19.cjs 验证管理员保存、匿名品牌读取、非法 Logo 返回 400、匿名读取管理接口返回 401。
