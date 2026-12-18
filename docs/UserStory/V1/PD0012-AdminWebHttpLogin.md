# PD0012 管理台同源登录与内网 HTTP

管理台使用 IAM 自身的 OIDC 授权码流程。默认页面只显示「IAM企业统一认证管理平台」和「去登录」，采用静态背景并适配手机。点击后进入统一认证页面。失败时显示错误并恢复按钮。

## 入口与信任边界

- 浏览器通过同一站点访问前端、认证页面、OIDC 和 API。生产环境允许 HTTP 入口，不强制跳转至 HTTPS。HTTPS 入口保持 Secure Cookie 和 HTTPS 重定向策略。
- 优先读取 `Authentication:Issuer`。未配置时在 Kestrel 绑定后根据实际监听地址和端口生成，通配地址优先选带网关的活动网卡 IPv4。容器映射端口时必须显式指定浏览器可达的入口。
- 本地 Angular 使用开发代理。AppHost 单独传入管理台代理的可信地址 `Authentication:AdminOrigin`，避免改变示例应用共用的签发地址。普通部署使用 Issuer。不得根据未经验证的请求 Host 自动登记地址。
- PKCE 始终使用 S256。浏览器缺少 SubtleCrypto 时由 @noble/hashes 计算 SHA-256，随机数仍使用 Web Crypto。HTTP 不能保护密码或令牌的传输机密性。

## 客户端登记

- 首次创建内置 AdminWebClient 时只登记登录路径 `/auth/callback` 和注销路径 `/`。浏览器发送完整地址，服务端按可信入口和对应路径匹配，授权与换码的 redirect_uri 必须一致。
- 第三方客户端须登记完整 HTTP(S) 地址。授权失败时也不能向未登记地址发送错误响应。
- 不迁移旧数据。应用已有的完整地址继续精确匹配，重启不改写已有配置。旧地址失效时需手动修正。

部署步骤见 [管理台同源部署](../../../README.md#管理台同源部署与内网-http)。
