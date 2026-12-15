# PT0011 授权策略

V1 · [PD0011](../../UserStory/V1/PD0011-AuthorizationPolicy.md) · implemented · 5/5

- [x] TASK-001 [REQ-001 / SC-001] 实现数据迁移、策略解析和管理端点。验证匿名拒绝、持久化、范围与继承。
- [x] TASK-002 [REQ-002 / SC-002] 接入两条授权交互链路，验证同意期限及永久开关。
- [x] TASK-003 [REQ-003 / SC-003] 接入令牌签发及刷新，校验各类到期时间。
- [x] TASK-004 [REQ-004 / SC-004] 接入会话与 MFA，验证普通及记住我回跳和时长，审查 MFA 分支。
- [x] TASK-005 [REQ-005 / SC-005] 同步契约与 Angular 客户端管理，运行构建、测试和 Linux Native AOT 联调。

## 2026-12-15 实现及验证

- 策略表和字段已合并至 Init，默认记录由 IAMMod.InitModule 初始化。新增全局配置、客户端可空字段、AuthorizationPolicyService、AdminUser 端点、审计和 JSON 源生成注册。客户端管理列表独立弹窗支持逐项继承。通过原生服务 OpenAPI 执行 `perigon g request .artifacts/policy-openapi.json .artifacts/policy-api -t angular`，同步策略相关接口。
- `dotnet build src/Services/ApiService --no-restore -v:q` 通过。WSLC Linux SDK 执行 `dotnet publish src/Services/ApiService -c Release -r linux-x64 --self-contained true -p:PublishAot=true --no-restore -o /out` 通过。HybridCache 仍有 IL2026、IL3053 等分析告警。原生实测发现 Perigon 表达式无法读取 Nullable.Value，已在查询外取值并重新发布验证。
- 原生服务 HTTPS 实测匿名 401、普通账号 403、管理员 GET / PUT、非法范围 400、全局读回、覆盖和恢复继承通过。客户端凭据模式设置 13 分钟，返回 780 秒。
- PKCE 登录、免确认、prompt=consent、关闭永久选项及强制提交 rememberConsent=true 通过。核对 PostgreSQL 同意记录 5 天、授权码 180 秒、普通会话 660 秒、记住我 4 天。换码及刷新均返回 1020 秒，访问令牌记录 17 分钟，刷新令牌 6 天。上述测试值只写入临时库。
- WebApp 下 `pnpm test --runInBand` 9 套 25 项通过，修正守卫测试的旧导入。`pnpm build` 通过，保留预算和 qrcode CommonJS 告警。MFA 成功分支已核对代码，未实测 OTP、浏览器点击及迁移回滚。HTTP 脚本为本地验证工具。
