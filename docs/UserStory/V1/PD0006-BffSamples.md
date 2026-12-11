# PD0006 ASP.NET Core 与 FastAPI SSO 示例

## 目标与需求

- REQ-001：提供独立 ASP.NET Core BFF 示例与 FastAPI + Jinja2 服务端示例，使用成熟 OIDC 库通过 IAM 授权码与 PKCE 登录，提供登录、回调、已登录状态及本地退出。
- REQ-002：每个应用使用独立机密客户端，Authority、客户端标识、密钥和回调地址可配置；浏览器不得获得 client secret 或 OAuth 令牌。
- REQ-003：会话具备安全 Cookie 与 CSRF 防护；服务端验证身份令牌，不依赖 IAM 尚未实现的静默登录或跨站注销。
- REQ-004：提供 IAM 注册、运行步骤及真实验证证据；标明未覆盖的生产能力和 AOT 影响。
- REQ-005：本地 AppHost 启动 FastAPI 示例并显示访问入口，机密通过配置提供，客户端登记与回调配置可复现。
- REQ-006：开发环境自动登记 FastAPI 示例机密客户端，AppHost 和 IAM 使用同一开发密钥；已有客户端及其密钥不被覆盖，生产环境不自动创建。

## 验收

- SC-001：未登录可发起登录，授权后回调建立独立本地会话，受保护页面显示用户身份。
- SC-002：授权码交换携带 PKCE verifier 和表单 client secret；错误凭据、state、回调和未授权访问不能被当作成功。
- SC-003：Cookie 与页面不包含令牌或密钥，退出仅在明确的本地和 IAM 会话边界内生效。
- SC-004：两个示例均提供明确配置和运行步骤；验证结果如实记录。

## 架构与边界

示例作为独立客户端，避免将其 OIDC 运行时依赖加入 IAM ApiService 的 Native AOT 发布闭包。ASP.NET Core 的 OIDC 中间件是否支持 Native AOT 必须以实际发布验证，不假设与 IAM 服务采用相同发布模式。FastAPI 会话与令牌需要服务端存储；不把已签名但可读取的 Cookie 当作密文存储。非生产示例须明确多实例、会话持久化和 TLS 责任。

## 当前状态

两个独立示例已完成真实 IAM 登录及受保护 API 调用；同一浏览器中先登录 ASP.NET Core BFF 后，FastAPI、React 和 Angular 均无需再次输入密码。ASP.NET Core BFF 的 win-x64 Native AOT 产物参与了该验证。IAM Native AOT 发布通过，其原生产物登录运行仍未覆盖；详见 [PT0006](../../Development/V1/PT0006-BffSamples.md)。

根目录 `usage.md` 提供 BFF、FastAPI/Jinja2 与浏览器直接接入的简短 AI 提示词；具体配置和验证证据保留在示例说明和 PT 中。

2026-12-11：FastAPI 加入本地 AppHost，使用 HTTPS 入口和独立 secret 参数。已验证资源启动、首页和授权跳转；AppHost 新配置下尚未使用已登记客户端完成完整回调，详见 PT0006。

同日后续验证：开发环境已自动登记 FastAPI 客户端并共享本地测试密钥；完整授权回调、受保护 API 及四系统 SSO 已通过。已存在客户端不会被初始化覆盖；公开的默认密钥仅供本地开发，不能用于生产。
