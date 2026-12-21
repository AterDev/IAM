# PT0011 授权策略

V1 · [PD0011](../../UserStory/V1/PD0011-AuthorizationPolicy.md) · implemented · 6/6

- [x] TASK-001 [REQ-001 / SC-001] 实现数据迁移、策略解析和管理端点。验证匿名拒绝、持久化、范围与继承。
- [x] TASK-002 [REQ-002 / SC-002] 接入两条授权交互链路，验证同意期限及永久开关。
- [x] TASK-003 [REQ-003 / SC-003] 接入令牌签发及刷新，校验各类到期时间。
- [x] TASK-004 [REQ-004 / SC-004] 接入会话与 MFA，验证普通及记住我回跳和时长，审查 MFA 分支。
- [x] TASK-005 [REQ-005 / SC-005] 同步契约与 Angular 客户端管理，运行构建、测试和 Linux Native AOT 联调。

- [x] TASK-006 [REQ-002 / SC-002] 普通授权按期限跨登录复用，长期授权无固定到期日，保留退出通知和撤销约束。

## 2026-12-21 授权与登录会话分离

ConsentManager 在现有 Properties 标记 user_consent，旧记录和自动授权仍绑定原会话。BrowserHtml 显示有效天数，管理台中英文区分长期授权。BackChannelLogoutService 同时按授权码 sid 查找接收方。无迁移和新增 JSON 类型。

`dotnet build src/Services/ApiService -v:q` 通过。隔离 PostgreSQL 18 下运行临时 Node HTTP 脚本，实测登录、同意、退出重登、30 天默认与 5 天覆盖、PKCE 换码、DELETE 撤销、过期、扩大 scope、prompt=consent/none、长期授权与禁用策略、旧记录和自动记录均符合预期。本地 HTTPS 回调接收退出通知并核对新会话 sid，通过。管理台独立授权页在已有同意或静默请求时交给 /connect/authorize 复核，未单独实测浏览器路由。WebApp 执行 `pnpm test --runInBand` 38 项和 `pnpm build` 通过。

WSLC SDK 中执行 `dotnet publish src/Services/ApiService -c Release -r linux-x64 --self-contained true -p:PublishAot=true --no-restore -o /out/result` 通过，保留 HybridCache IL2026、IL3053、IL2104 告警。运行原生产物并执行 `node .artifacts/remember2.cjs`（本地临时脚本），复验 30 天授权、退出重登、PKCE 换码及撤销、到期、范围扩大、强制与静默请求、长期授权及禁用策略通过。

## 2026-12-15 实现及验证

- 策略表和字段已合并至 Init，默认记录由 IAMMod.InitModule 初始化。新增全局配置、客户端可空字段、AuthorizationPolicyService、AdminUser 端点、审计和 JSON 源生成注册。客户端管理列表独立弹窗支持逐项继承。通过原生服务 OpenAPI 执行 `perigon g request .artifacts/policy-openapi.json .artifacts/policy-api -t angular`，同步策略相关接口。
- `dotnet build src/Services/ApiService --no-restore -v:q` 通过。WSLC Linux SDK 执行 `dotnet publish src/Services/ApiService -c Release -r linux-x64 --self-contained true -p:PublishAot=true --no-restore -o /out` 通过。HybridCache 仍有 IL2026、IL3053 等分析告警。原生实测发现 Perigon 表达式无法读取 Nullable.Value，已在查询外取值并重新发布验证。
- 原生服务 HTTPS 实测匿名 401、普通账号 403、管理员 GET / PUT、非法范围 400、全局读回、覆盖和恢复继承通过。客户端凭据模式设置 13 分钟，返回 780 秒。
- PKCE 登录、免确认、prompt=consent、关闭永久选项及强制提交 rememberConsent=true 通过。核对 PostgreSQL 同意记录 5 天、授权码 180 秒、普通会话 660 秒、记住我 4 天。换码及刷新均返回 1020 秒，访问令牌记录 17 分钟，刷新令牌 6 天。上述测试值只写入临时库。
- WebApp 下 `pnpm test --runInBand` 9 套 25 项通过，修正守卫测试的旧导入。`pnpm build` 通过，保留预算和 qrcode CommonJS 告警。MFA 成功分支已核对代码，未实测 OTP、浏览器点击及迁移回滚。HTTP 脚本为本地验证工具。
