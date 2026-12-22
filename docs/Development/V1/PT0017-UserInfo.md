# PT0017 UserInfo 用户资料

V1 · [PD0017](../../UserStory/V1/PD0017-UserInfo.md) · implemented · 2/2

- [x] TASK-001 / REQ-001 精简 UserInfo DTO，按授权范围读取企业资料。
- [x] TASK-002 / REQ-002 对齐发现文档、OpenAPI 和 Angular 客户端，验证 Native AOT。

## 2026-12-21 验证

DiscoveryManager 通过 UserInfoDto.FromEntity 按范围映射，使用现有 JSON 源生成并移除 AddressClaimDto。OAuthEndpoints 声明成功响应类型，支持多个 scope 声明。无需数据库迁移。

- `dotnet build src/Services/ApiService --no-restore -v:q` 通过。WSLC SDK 执行 `dotnet publish src/Services/ApiService -c Release -r linux-x64 --self-contained true -p:PublishAot=true --no-restore -o /out/result` 通过，保留 HybridCache IL2026、IL3053、IL2104 告警。
- 隔离 PostgreSQL 18 和原生产物下运行临时 `node .artifacts/info-check.cjs`，使用 PKCE 访问令牌验证 openid、追加 email、追加 profile、两者同时追加，分别返回 1、2、8、9 个字段。验证匿名 401、无域信息时省略字段、发现文档和 OpenAPI 字段集合。企业资料使用测试库样本，未连接真实 AD。
- `perigon g request .artifacts/info-openapi.json .artifacts/info-api -t angular` 生成客户端，同步 UserInfo 模型和方法返回类型。WebApp 执行 `pnpm test --runInBand` 43 项及 `pnpm build` 通过，保留包体积及 qrcode 告警。
