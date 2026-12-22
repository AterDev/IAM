# IAM 登出与跨域一致性

- Iteration: `V1`
- Plan Task: `PT0015-LogoutAndCorsConsistency`
- Source: [PD0015](../../UserStory/V1/PD0015-LogoutAndCorsConsistency.md)
- Status: `in-progress`
- Progress: `7/7 实现，运行验收待补`

## 目标与范围

修复 IAM 默认 CORS 策略被模块策略覆盖的问题，确保登出后旧 access token 无法访问资源，并使管理台和 OIDC 示例的状态存储、刷新并发和 SSO 登出行为符合 [PD0015](../../UserStory/V1/PD0015-LogoutAndCorsConsistency.md)。

## 计划与约束

- CORS 相关实现位于 `src/Definition/ServiceDefaults/WebExtensions.cs`、`src/Modules/IAMMod/ModuleExtensions.cs` 和 ApiService 配置。默认行为使用 AllowAnyOrigin、AllowAnyMethod、AllowAnyHeader，显式来源配置保持兼容。
- 令牌失效检查位于 `src/Modules/IAMMod/Managers/TokenManager.cs`、会话校验服务和资源鉴权链路。会话校验每次按 `userId + sid` 查询数据库，活动时间最多每 5 分钟同步一次，删除会话校验缓存及对应 JSON 注册。不得以放宽 JWT 校验或抑制 AOT 警告掩盖失效问题。
- 前端改动位于 `src/ClientApp/WebApp/src/app/services/auth.service.ts` 与 `src/Services/FrontSampleService/src/app/shared/oidc-session.service.ts`，保持静态 TypeScript 契约，不新增运行时反射或动态依赖。
- 验证至少覆盖 ApiService 构建、前端构建和 Jest；涉及资源访问与登出时补充可复现的 HTTP/浏览器流程。若改动 endpoint、令牌序列化或鉴权发布路径，评估 Native AOT 发布验证。

## 任务

- [x] TASK-001 [REQ-001] 统一 IAM CORS 默认策略并移除开发配置中写死的来源
  - Depends on: none
  - Done when: 空来源配置仍允许内网跨域请求，显式来源配置和通配子域名行为保持可用
  - Verify: `dotnet build src/Services/ApiService/ApiService.csproj -c Release`

- [x] TASK-002 [REQ-002] 修复登出后的 access token 会话失效链路
  - Depends on: none
  - Done when: 登出后用原 access token 请求受保护资源返回 401，refresh token 不能恢复已撤销会话
  - Verify: 登出流程 HTTP/浏览器回归，检查旧令牌资源请求状态码

- [x] TASK-003 [REQ-003] 让 OIDC userStore 使用 localStorage 并验证跨标签页恢复
  - Depends on: none
  - Done when: 同源标签页和刷新读取同一用户状态，登出清理共享状态
  - Verify: `pnpm --dir src/Services/FrontSampleService build` 或项目实际前端构建命令

- [x] TASK-004 [REQ-004] 为刷新增加同页单飞和 `navigator.locks` 跨标签页串行
  - Depends on: TASK-003
  - Done when: 并发触发只发送一次有效刷新请求，轮换 refresh token 不发生重用冲突
  - Verify: WebApp/示例 Jest 或浏览器并发刷新场景

- [x] TASK-005 [REQ-005] 为 IAM 登出 URL 显式携带 `client_id`
  - Depends on: TASK-003
  - Done when: RP-Initiated Logout 导航参数包含客户端 ID、回跳地址和可用的 id_token_hint
  - Verify: 前端测试或浏览器导航 URL 检查

- [x] TASK-006 [REQ-006] 移除 SSO 登出时本地 `/SystemUser/logout/{id}` 调用
  - Depends on: TASK-002, TASK-003
  - Done when: IAM 负责会话失效，前端退出不再因本地 401 产生未处理错误
  - Verify: SSO 双向退出流程与前端测试

- [x] TASK-007 [REQ-007] 强制用户令牌和授权码绑定 `sid`，保留显式客户端凭据与设备流豁免
  - Depends on: TASK-002
  - Done when: 缺少 `sid` 的用户授权码、访问令牌和刷新令牌被拒绝；仅 `gty=client_credentials` 与 `gty=urn:ietf:params:oauth:grant-type:device_code` 可跳过会话校验，旧无标记设备令牌要求重新授权
  - Verify: `scripts/TestSso.cjs` 增加 IAM 直连 `/connect/session-status` 与 `/connect/userinfo` 的 200/401 断言，并执行设备流与客户端凭据回归

## 实现记录

### `2026-12-21` — 后端会话校验与直连断言

- Status: `in-progress`
- Implementation: `SessionValidationService` 改为每次按 `userId + sid` 查询活跃 `LoginSession`，活动时间每 5 分钟写回；移除会话缓存状态、缓存序列化注册和会话创建/撤销时的缓存同步。JWT 认证拒绝无 `sid` 的用户令牌，仅显式 `gty=client_credentials` 与 `gty=urn:ietf:params:oauth:grant-type:device_code` 豁免。授权码和刷新令牌缺少 `sid` 时拒绝，旧无标记设备刷新令牌不能继续使用。开发 CORS 来源清空并默认允许任意来源。`scripts/TestSso.cjs` 增加 IAM 直连 session-status/userinfo 的 200/401 断言。
- Code evidence: `src/Modules/IAMMod/Services/SessionValidationService.cs`, `src/Modules/IAMMod/ModuleExtensions.cs`, `src/Modules/IAMMod/Managers/TokenManager.cs`, `scripts/TestSso.cjs`
- 授权码交换和刷新也校验会话。管理台和 Angular 示例共用各自同源的 localStorage，刷新采用同页单飞和 Web Locks，获锁后重新读取令牌。示例在 401 后最多重试一次，登出通过 customParamsEndSessionRequest 显式传 client_id。管理台已带 client_id，两端均未发现调用 /SystemUser/logout/{id}。
- 前端证据见 WebApp 的 auth.service.ts、auth.service.spec.ts 和 FrontSampleService 的 app.config.ts、oidc-session.service.ts。

## 验证与 AOT

- `dotnet build src/Services/ApiService -c Release --no-restore` 通过。
- 临时 .NET 宿主加载 AddIAMMod，断言空来源、白名单、无凭据 CORS 及缺 sid 的用户、设备、客户端凭据令牌分支，均通过。
- `pnpm --dir src/ClientApp/WebApp exec jest --runInBand` 通过 12 套 38 项，含同页合并与获锁后复用其他标签页新令牌。
- `pnpm --dir src/ClientApp/WebApp build` 和 `pnpm --dir src/Services/FrontSampleService build` 通过，管理台有 qrcode CommonJS 警告。
- `node --check scripts/TestSso.cjs` 通过。新增 IAM 直连及登出 client_id 断言。`node scripts/TestSso.cjs` 缺 E2E_USER_EMAIL、E2E_USER_PASSWORD，目标端口未监听。待集成环境验证旧令牌、真实多标签页、设备流和客户端凭据。
- 删除会话缓存 JSON 注册，无新增 DTO、动态代码或迁移。`dotnet publish src/Services/ApiService -c Release -r linux-x64` 在 Windows 报 Cross-OS native compilation is not supported，待 Linux 发布及启动验证。

2026-12-22 复核。Debug ApiService 与隔离 PostgreSQL 18 上完成授权码登录，确认 aud 含 IAM.SELF。临时脚本 node iam19.cjs 检查 session-status、userinfo 和 permissions 均为 200。将该测试会话置为失效后，同一访问令牌请求三个接口均返回 401。未覆盖真实多标签页、设备授权及完整 SSO 登出。
