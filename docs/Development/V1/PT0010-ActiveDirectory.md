# PT0010 Windows AD 域登录实施计划

V1 · [PD0010 需求、配置与企业测试步骤](../../UserStory/V1/PD0010-ActiveDirectory.md) · in-progress · 11/12

## 2026-12-21 用户名、职位和组织同步

- [x] TASK-011 [REQ-009 / SC-009] 同步 title 和 OU 路径，验证建号、复用、调岗、手工关系保护、升级与 Native AOT。
- [x] TASK-012 [REQ-010 / SC-010] 映射别名和员工编号，保留域登录名和稳定绑定。

ActiveDirectoryService 从同一次 LDAP 查询构造 AdAccountDto。UserManager 在事务中同步用户、绑定、组织路径和成员关系。按绑定、规范化用户名和缺失节点加 PostgreSQL 事务锁。Users.Position 和 OrganizationUsers.IsAdSynced 已于 2026-12-22 并入唯一 Init 基线，见 [PT0016](PT0016-WebsiteSettings.md)。用户列表及详情只读显示职位，OpenAPI 已核对两个 DTO。

- `pwsh ./scripts/Migrations.ps1 List`、`dotnet build src/Services/ApiService --no-restore -v:q` 通过。WebApp 执行 `pnpm i18n:keys`、`pnpm test --runInBand`（43 项）、`pnpm build` 通过，保留包预算和 qrcode 告警。
- WSLC SDK 执行 `dotnet publish src/Services/ApiService -c Release -r linux-x64 --self-contained true -p:PublishAot=true --no-restore -o /out/result` 通过，保留 HybridCache IL2026、IL3053、IL2104。隔离 PostgreSQL 18 旧库升级及新库启动通过。
- 使用回环模拟 LDAP、原生产物和临时 `node .artifacts/ou-test/login.cjs 3` 验证三次并发首登只有一个用户和一条直属关联。核对父级、层级、路径、转义逗号与加号、UTF-8、同名不同分支、重登改职位、手工关系保留、迁出 OU、用户名改名、空白别名回退工号 00123、双空回退域账号。错误密码和重名均拒绝，重名未写入组织或职位。
- 未执行迁移回滚和真实企业域测试。TASK-007 仍待实际部署环境复验。

## 2026-12-21 运行镜像说明

- [x] TASK-010 [REQ-001 / SC-001] 在 README 和 PD0010 补充 libldap2 安装、最终镜像检查和 LDAPS 信任要求。

已核对发布脚本和当前 linux/amd64 基础镜像各层，未发现 libldap2。文档链接检查及 `git diff --check` 通过。仅修改文档，无 AOT 构建变更。未执行示例构建，最终镜像和真实域复验仍由 TASK-007 跟踪。

用户已验证两种客户端均可登录。后续仅保留 Microsoft 实现，支持显式选择传输模式并同步域用户资料。

## 2026-12-15 单入口及用户资料同步

- [x] TASK-008 [REQ-003、REQ-007 / SC-003、SC-007] 移除 Novell，验证默认 LDAPS、显式明文 LDAP 和错误码 49 无重试。
- [x] TASK-009 [REQ-008 / SC-008] 新增可空显示名和描述，验证迁移、建号、重复登录同步及契约。

ActiveDirectoryOptions 按 EnableTLS 选择默认端口，显式 Port 优先。ActiveDirectoryService 只做一次显式绑定，目录查询增加 displayName 和 description。BrowserHtml 仅显示一个域入口。相关列已合并到 Init 基线。UserManager 同步非空资料，UserItemDto 与 UserDetailDto 返回新字段。

复用下文还原、构建、发布命令及临时环境。本地 ApiService 构建 0 警告、0 错误。Linux Native AOT 发布通过，仍有 5 条 HybridCache 相关 IL 告警。使用原生产物导出 OpenAPI 并重新生成两个 Angular 用户模型，WebApp 的 pnpm build 通过，仍有包体积及 qrcode 告警。

WSLC 回环模拟目录和 PostgreSQL 18 验证结果如下。

- 未指定端口时，默认 TLS 连接 636。首次建号写入 Alice TLS 和 TLS directory record。证书主机名不符时登录失败，未产生明文绑定。
- EnableTLS=false 连接 389，原 User.Id 不变，资料更新为 Alice Plain 和 Plain directory record。相同资料再登录，UpdatedTime 不变。两个模式的错误密码均只记录一次结果 49，没有查询或重试。
- 未进行真实企业域明文测试。管理员需要确认域策略、受保护网络、存量升级和最终镜像依赖。

## 原双库对比任务与进度

- [x] TASK-001 [REQ-001、REQ-003 / SC-001、SC-003] 确定单域 LDAPS、无额外网关的接入方式。确认两套库在 IAM 服务端运行，凭据提交到统一登录页。
- [x] TASK-002 [REQ-001、REQ-007 / SC-001、SC-007] 依赖 001。两库同时进入 ApiService 的 Linux Native AOT 发布闭包并在模拟目录完成加密绑定、查询和证书拒绝测试。
- [x] TASK-003 [REQ-002 / SC-002] 依赖 001。增加默认关闭的配置、匿名网站接口、JSON 元数据、OpenAPI 与 Angular 客户端，核对开关和响应字段。
- [x] TASK-004 [REQ-004、REQ-005、REQ-006 / SC-004、SC-005、SC-006] 依赖 001。完成实体、迁移、稳定身份绑定与域用户本地凭据限制。在独立 PostgreSQL 验证首次建号、跨库复用、锁定和已删除绑定。
- [x] TASK-005 [REQ-003、REQ-006、REQ-007 / SC-003、SC-006、SC-007] 依赖 002–004。接入原浏览器登录、MFA、Cookie 和会话。验证无效凭据、MFA 分流、失败不签发会话。
- [x] TASK-006 [REQ-002、REQ-003 / SC-002、SC-003] 依赖 005。统一页提供两个独立入口，验证防伪、非法输入、错误回显、关闭后拒绝访问及 WebApp 构建。
- [ ] TASK-007 [REQ-001 至 REQ-008 / SC-001 至 SC-008] 用户确认原 Microsoft、Novell 均可登录。待按 PD 在最终镜像和真实域复验单入口、资料、域策略、权限、账号冲突、异常、MFA、回跳及退出，检查存量升级和回退。

## 2026-12-15 实现证据

- `Directory.Packages.props`、`src/Modules/IAMMod/IAMMod.csproj` 引入 System.DirectoryServices.Protocols 11.0.0 和 Novell.Directory.Ldap.NETStandard 4.0.0。两种连接由 `Services/ActiveDirectoryService.cs` 管理。配置位于 `src/Services/ApiService/appsettings.json` 的 Authentication.ActiveDirectory 节。
- `src/Definition/Entity/IAMMod/User.cs`、`EntityFramework/Migrations/20261215084700229_Init.cs` 和 `IAMMod/Managers/UserManager.cs` 覆盖身份写入、锁定和本地密码限制。自动建号不存储域密码。
- `ApiService/Browser/BrowserHtml.cs`、`BrowserEndpoints.cs`、`BrowserFlowState.cs` 复用登录链路。匿名 `SiteEndpoints` 与页面共享开关，生成的客户端位于 `src/ClientApp/WebApp/src/app/services/api`。

## 验证结果

1. 仓库根 `dotnet restore src/Services/ApiService`、`dotnet build src/Services/ApiService --no-restore -v:q` 通过。最终本地增量构建 0 警告、0 错误。
2. WSLC 使用 `mcr.microsoft.com/dotnet/sdk:11.0-resolute-aot`，SDK 11.0.100。将源码复制到 /work，使用只读 NuGet 包缓存。以下命令在容器 /work 执行通过。

```sh
dotnet restore src/Services/ApiService -r linux-x64 -p:PublishAot=true --packages /cache -s /feed
dotnet publish src/Services/ApiService -c Release -r linux-x64 --self-contained true -p:PublishAot=true --no-restore -o /out
```

3. 首次复合匿名类型索引产生 IL2026。按单域约束改为对有效 AdUserName 建唯一索引并重新发布。最终日志中 5 条 IL 告警均来自 Microsoft.Extensions.Caching.Hybrid（IL2026、IL3053、IL2104），没有两套 LDAP 库或新索引相关告警。未添加告警抑制，HybridCache 风险仍需独立处理。
4. 在上述容器运行 `/out/ApiService`，独立 PostgreSQL 18 空库由 DatabaseInitializationWorker 迁移。回环 TLS 模拟目录返回合成的用户属性和固定 GUID。经 HTTPS 获取防伪令牌后分别 POST 两种 provider，收到 Bind、Search 和 Unbind。最初模拟端发送结果后立即断开时 Novell 偶发拒绝登录，改为等待客户端解绑后连续三轮均返回 302。错误密码、证书名称不匹配、账号锁定、已删除绑定均拒绝，两库均跳转到 MFA 且没有预签会话。关闭自动建号时无新用户，开启后两库并行首次请求均成功，数据库中为一个用户、一条绑定、两条会话。仅验证一次并行提交，不覆盖所有并发时序。
5. Windows 临时 PostgreSQL 集群及 Debug API 使用本地临时脚本 `pwsh -File .artifacts/ad-login-http-smoke.ps1 -KeepArtifacts` 检查配置、开关、两个页面、伪造请求、非法用户名及密码不回显，通过。模拟目录和测试脚本为本次本地验证工具，未作为仓库测试套件交付。
6. 原生产物 `GET /openapi/v1.json` 返回 200，包含 Site_GetConfiguration 和布尔字段 adLoginEnabled。使用 `perigon g request .artifacts/ad-openapi.json .artifacts/ad-api -t angular` 生成后仅同步 Site 相关改动。WebApp 下 `pnpm build` 通过，存在初始包体积与 qrcode CommonJS 告警。

模拟目录不会实施企业目录策略。SDK 容器已带 libldap，不能据此推断最终 runtime-deps 镜像已带相同依赖。部署时核对企业 CA 和 libldap，回退按 PD 保留域身份限制。

2026-12-15 补充 [Microsoft LDAP 跨项目 AI 提示词](Microsoft-LDAP.md)，归纳配置、绑定、账号关联和验证要求。仅文档，无新增 AOT 影响。
