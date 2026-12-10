# PD0005 React + ASP.NET Core 跨站 SSO 示例

## 目标

增加一个独立的前后端分离示例，用 React 浏览器应用和 ASP.NET Core API，配合现有 Angular 示例站点，模拟一个网站登录后访问另一个网站仍保持登录状态的企业统一认证场景。示例必须通过 IAM 的标准 OpenID Connect 授权码 + PKCE 流程接入，不在各站点复制用户名密码或共享应用私有令牌。

## 需求

- REQ-001：新增一个 React SPA 与 ASP.NET Core API 组成的前后端分离示例；前端使用 Public OIDC client，API 使用 Bearer token 校验 IAM 签发的令牌。
- REQ-002：为 React 示例注册独立的 `ReactSampleClient`、回调地址、登出回调地址、作用域和 `ReactSampleAPI` resource；不得复用 `AdminWebClient` 的 client id。现有 Angular 站点继续使用 `FrontSampleClient`。
- REQ-003：以现有 Angular 站点 A（规划地址 `http://localhost:4201`）和新增 React 站点 B（规划地址 `http://127.0.0.1:4202`）模拟本地不同主机来源；React 示例 API 规划地址为 `https://localhost:9002`，IAM 规划地址为 `https://localhost:9900`，最终以 Aspire 实际输出为准。真实不同域部署必须使用各自 HTTPS 域名并分别注册回调地址。
- REQ-004：站点 A 完成 IAM 登录后，站点 B 再发起授权请求时应因 IAM SSO 会话免去再次输入密码；站点 B 仍必须完成自己的授权码回调和本地令牌建立，不得把站点 A 的前端存储当作登录凭据。
- REQ-005：示例 API 至少提供一个受保护端点，验证 `Authority`、Audience/Resource、scope 和过期令牌；未登录、错误 audience、缺少 scope 和过期令牌均有可观察的失败结果。
- REQ-006：站点注销说明并验证本地注销、IAM 全局注销请求和跨站会话影响；明确不同站点的本地会话、IAM SSO Cookie、Access Token/Refresh Token 之间的边界，不把当前 API 的 JWT 校验误写成实时撤销广播。
- REQ-007：AppHost 编排 React 示例 API、React 站点和 IAM 依赖，配置使用环境变量或 Aspire 引用，不将 client secret 放入 SPA。

## 验收场景

- SC-001：首次访问站点 A，跳转 IAM 登录并回调成功，站点 A 可调用受保护 API。
- SC-002：在站点 A 已登录的浏览器中访问站点 B，站点 B 跳转 IAM 后无需再次输入密码，回调成功并可调用自己的受保护 API。
- SC-003：Angular 站点 A 使用 `FrontSampleClient`，React 站点 B 使用 `ReactSampleClient`，两者使用不同 client id、redirect URI 和本地会话；修改其中一个客户端配置不会让另一个客户端误用授权结果。
- SC-004：回调地址不匹配、未配置 CORS、缺少 API scope、错误 audience、过期令牌和用户拒绝授权时，文档记录预期错误及排查方法。
- SC-005：记录从一个站点发起 IAM 全局注销请求后的实际响应、各站点本地状态清理行为和另一个站点的后续授权结果；跨站注销广播或 JWT 实时撤销若未实现，必须明确标为待验证/未覆盖。
- SC-006：React 生产构建、ASP.NET Core API 构建、AppHost 启动和必要的 Native AOT/Trim 检查均有实际命令与结果记录；未执行的验证不得标记为通过。

## 安全与边界

- Redirect URI 是 IAM 授权回调白名单；CORS 是浏览器跨源 API 请求白名单；两者必须分别配置。
- React SPA 只能使用 Public client + PKCE，不保存 client secret。API 的机密配置只存在服务端配置或安全参数中。
- 跨站 SSO 依赖 IAM 域的会话 Cookie 和新的授权请求，不依赖不同站点之间共享 Cookie。生产部署必须使用 HTTPS、稳定 Issuer、正确 Cookie SameSite/Domain 策略和受信任的域名。
- 示例用于验证接入链路，不宣称已经完成生产级多租户、跨域注销广播、刷新令牌轮换、MFA 或联邦身份治理。

## 实现状态（2026-12-02）

- 2026-12-10：根目录 `usage.md` 增加其他系统的 SSO 接入提示词；现有示例及其验证范围不变。

- 已加入 React 站点、ASP.NET Core API、AppHost 编排和开发环境 `ReactSampleClient` / `ReactSampleAPI` 初始化；初始化只在客户端不存在时创建，不覆盖已有客户端。
- 已修正 Client 实体与现有迁移的列映射、授权请求的标准 query 绑定，并让 JWKS 与令牌签名解析兼容 PKCS#1 和 SubjectPublicKeyInfo（SPKI）公钥格式。
- 已验证 Angular 登录后访问 React 时无需再次输入密码，但首次使用独立 React 客户端仍需完成该客户端的授权确认；JWKS 公钥恢复已验证。
- 端到端已验证：Angular 登录显示已登录；React 同浏览器免输入密码显示 `admin`；React 受保护 API 返回 200；匿名请求返回 401；Angular `SampleAPI` token 调 React API 返回 401；允许与不允许的 CORS 来源均符合预期；JWKS RSA 公钥发布正常。
- `PermissionManager` 的当前用户权限查询已修复，Angular `GET /api/Permissions/user-permissions` 返回 200。
- OAuth Logout 已改为 `[AsParameters]` + `LogoutRequestDto` `[FromQuery]`；浏览器验证 React 注销回到首页并显示未登录，再次授权要求输入 IAM 密码；未注册 `redirect_uri` 返回 `invalid_request`。
- 授权确认已移除客户端提交 `consent_granted=true` 的信任绕过，只依据服务端授权记录决定是否跳过确认。安全回归已通过：未授权 `AdminWebClient` 的有效授权请求即使携带 `consent_granted=true`，登录后仍进入授权确认。
- 当前站点注销不会立即清除其他站点已有令牌；用户拒绝授权、过期/刷新令牌、跨站注销广播和 JWT 实时撤销仍待验证。授权确认修复后的 IAM Native AOT publish 已退出 0，保留既有 HybridCache `IL2026`、`IL3053`、`IL2104` 警告；win-x64 原生产物尚未运行，不能据此宣称 AOT 已完成。
