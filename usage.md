# IAM 单点登录接入提示词

## Angular + ASP.NET Core API

```text
仅对受信任的自有客户端预授权所需范围。请在当前前后端分离项目接入 https://iam.xxx.com，使用 OIDC 授权码 + PKCE S256。Angular 直接对接 IAM，不添加 BFF。

1. 在 IAM 登记 Public / Spa 客户端，不配置密钥。登记精确的 HTTPS 登录回调 /auth/callback 和退出返回 /logged-out，申请 openid profile 和业务 API 所需 scope，关联目标 API 资源。
2. 使用 angular-auth-oidc-client。应用启动或刷新时，统一处理 OIDC 回调并恢复本地登录状态。异步路由守卫等待同一次初始化完成，期间显示加载状态，避免闪现受保护内容或误跳登录页。
3. 首次打开首页、直接访问或刷新受保护路由时，按以下顺序判断：
   - 有有效 Access Token：携带 Bearer Token 请求当前用户及权限接口，确认会话仍有效。不要只判断浏览器里是否存着令牌。
   - 无有效令牌：保存站内目标路径，通过浏览器顶层跳转到 IAM，使用 prompt=none 尝试一次静默授权。由库处理 state、nonce、PKCE 和令牌校验。成功后加载权限并返回原路径。
   - IAM 返回 login_required 或 consent_required：显示“SSO 登录”按钮，点击后发起交互授权。登录回调、退出页和错误页不触发自动授权，防止循环跳转。
   - 网络异常：显示重试入口，暂不放行受保护页面。
4. 每次进入受保护路由，先确认身份，再按路由要求检查权限。已登录但无权访问时显示 403，不重新登录。并发守卫共享权限加载结果，退出或切换账号时清空缓存。
5. ASP.NET Core 使用 JwtBearer 独立校验签名、Issuer、Audience、有效期和接口权限。对用户令牌携带原 Bearer Token 请求 IAM 的 GET /connect/session-status，确认会话仍有效。未认证返回 401，权限不足返回 403。
6. 窗口恢复焦点时，已登录则复查受保护接口，停留在登录页则尝试一次静默授权。收到 401 时清除本地身份和权限。主动退出时通过库发起 IAM 退出，显示“已退出”和“返回登录页”。无需定时轮询。
7. 验收直接打开受保护链接、刷新后保留原页面、其他系统已登录时自动进入、无权限显示 403、跨系统退出后刷新无法进入。
```

## FastAPI + Jinja2

```text
请在当前服务端渲染项目接入 https://iam.xxx.com，使用 Authlib 和 OIDC 授权码 + PKCE S256。

1. 在 IAM 登记 Confidential / Web 客户端，配置精确的 HTTPS 登录回调 /auth/callback、退出返回 /logged-out 和后端退出通知 /backchannel-logout。服务端配置 issuer、client_id、client_secret、公开地址和 openid profile，按需申请 email。
2. 保留或新建 Jinja2 登录页。每次访问或刷新受保护页面时，FastAPI 先验证服务端会话，再检查页面权限。已登录但无权限返回 403。首页或受保护页面无有效会话时，保存站内目标路径，用 prompt=none 尝试一次静默授权，成功后返回原路径。需要交互时显示“SSO 登录”按钮，点击后跳转 IAM。回调失败和退出页不再自动重试。回调中使用 Authlib 校验 state、nonce 和 ID Token，服务端以 client_secret_post 和本次登录的 code_verifier 换取令牌。
3. 服务端保存令牌和会话，浏览器只保存 Secure、HttpOnly、SameSite=Lax 的会话标识。业务请求验证会话，写操作防护 CSRF。
4. 用户退出时清除本地会话并发起 IAM 退出。接收 IAM POST 的 logout_token，使用 JWKS 验签，校验 iss、aud、iat、exp、退出事件和 sid，拒绝 nonce，按 jti 防重放并按 sid 撤销会话。退出页显示“已退出”和“返回登录页”。
5. 同一浏览器双向测试首次登录、跨系统免输密码、退出及重新登录。分别验证后端会话和旧访问令牌何时失效。
```
