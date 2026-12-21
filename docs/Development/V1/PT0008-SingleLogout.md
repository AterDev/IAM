# PT0008 单点退出

- [x] 2026-12-21 [PT0011 TASK-006](PT0011-AuthorizationPolicy.md) 复用同意后按授权码 sid 补齐通知接收方。隔离库实测新会话退出时本地 HTTPS 回调收到 POST 并返回 200，退出令牌 sid 与新会话授权码一致。

- [x] 按 [PD0008](../../UserStory/V1/PD0008-SingleLogout.md) 在独立库运行 AppHost 和 Edge，执行 node scripts/TestSso.cjs 通过。
- [x] FastAPI 先登录，Angular 复用会话并直接换取令牌。S256、无密钥、JwtBearer、天气、授权和权限接口验证通过。
- [x] FastAPI 退出后，原 Angular JWT 访问 API 返回 401。Angular 重新登录，FastAPI 免输密码。关闭 Python 页面后从 Angular 退出，Python 会话及用户 JWT 均失效。
- [x] 初始开发库仅包含 AdminWebClient、AngularSampleClient 和 FastApiSampleClient，三者均要求 PKCE，只有 FastAPI 持有密钥并登记后台退出地址。登录、授权、令牌、审计记录均为零。
- [x] 两个 Angular 项目生产构建和两个 API 的 win-x64 Native AOT 发布通过。管理后台有包体预算和 qrcode CommonJS 警告，ApiService 依赖 Microsoft.Extensions.Caching.Hybrid 有 IL2104。浏览器验证使用开发模式。
- [x] 开发环境种子增加普通账号 test，两个自有示例按预授权范围签发授权码。使用该账号执行 node scripts/TestSso.cjs 通过，覆盖新开 Angular、切回已有 Angular 标签页、反向自动登录、双向退出、整个流程未出现授权确认、自身权限 200 与管理权限树 403。Angular 构建与 ApiService win-x64 Native AOT 发布通过，依赖仍有 IL2104 警告。
