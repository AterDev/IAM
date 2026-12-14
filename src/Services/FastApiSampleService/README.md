# FastAPI + Jinja2 单点登录

从 AppHost 启动后打开 https://localhost:4301，已有 IAM 会话时自动进入。未登录时点击“SSO 登录”。FastAPI 通过 Authlib 完成授权码与 PKCE 验证，Jinja2 渲染页面。服务端按会话保护 /api/protected。

| 配置 | 本地值 |
| --- | --- |
| IAM_ISSUER | https://localhost:9900 |
| APP_ORIGIN | https://localhost:4301 |
| IAM_CLIENT_ID | FastApiSampleClient |
| IAM_SCOPE | openid profile email |
| 登录回调 | https://localhost:4301/auth/callback |
| IAM_POST_LOGOUT_REDIRECT_URI | https://localhost:4301/?logged_out=1 |
| 后端退出通知 | https://localhost:4301/backchannel-logout |

FastAPI 是机密客户端。密钥用于验证应用身份，PKCE 将授权码绑定到发起请求的登录流程，防止授权码注入。按 [RFC 9700 §2.1.1](https://www.rfc-editor.org/rfc/rfc9700.html#section-2.1.1) 的建议，两者同时使用。

AppHost 注入 IAM_CLIENT_SECRET 与 SESSION_SECRET。独立部署时使用独立的随机密钥，保持 HTTPS 和安全 Cookie。示例使用进程内会话，多实例部署需共享会话和重放记录。

[两个系统的联调方法](../../../docs/Development/V1/第三方应用接入与示例验证.md)
