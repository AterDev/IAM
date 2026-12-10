# IAM SSO 接入提示词

选择适合当前项目的提示词，替换 IAM 地址后交给 AI 执行。

## 前后端分离：Vue 3、Angular 或 React + BFF

```text
请检查当前项目，为前端和后端接入 IAM 单点登录。
IAM 地址：https://iam.xxx.com

1. 检查现有登录、前端框架和后端技术栈。已有登录页面则增加“SSO 登录”按钮；没有则新增登录页面，点击后跳转 IAM。
2. 优先由现有后端承担 BFF：使用成熟的 OpenID Connect 类库实现 Authorization Code + PKCE 登录、回调和服务端会话。ASP.NET Core 使用官方 OpenID Connect，Python 使用 Authlib，Node.js 使用 openid-client，Spring 使用 Spring Security OAuth2 Login。
3. 前端按环境配置 IAM 公开地址和 BFF 地址；后端配置 IAM Authority、客户端 ID、密钥、回调地址、scope 和 API 地址。密钥及令牌仅保存在服务端，浏览器通过安全会话访问 BFF。
4. 配置后端受保护 API，验证 IAM 签发的 Access Token，并检查 issuer、audience、scope 和有效期。
5. 列出需要在 IAM 中登记的独立机密客户端、精确登录和登出回调、scope 与 API resource。当前 IAM 令牌请求使用 client_secret_post；ASP.NET Core 授权回调使用 query 响应模式。缺少客户端信息时使用明确的占位配置，并列出待提供的信息。
6. 验证登录、回调、受保护 API 和退出；在同一浏览器登录另一个已接入 IAM 的系统，检查是否无需再次输入密码。说明已完成与未执行的验证。
```

## 前后端未分离：FastAPI + Jinja2

```text
请检查当前 FastAPI + Jinja2 项目，为其接入 IAM 单点登录。
IAM 地址：https://iam.xxx.com

1. 保留现有登录页面并增加“SSO 登录”按钮；没有登录页面则新增页面，点击后跳转 IAM。
2. 使用 Authlib 实现服务端 OpenID Connect Authorization Code + PKCE 登录和回调，配置 client_secret_post，登录成功后建立服务端会话。
3. 服务端按环境配置 IAM 地址、客户端 ID、密钥、回调地址、scope 和需要调用的 API 地址；页面通过本系统登录入口发起登录。密钥和令牌保存在服务端。
4. 列出 IAM 中需要登记的独立机密客户端、精确回调、scope 和 API resource；缺少信息时使用占位配置并列出待提供的信息。
5. 验证登录、回调、受保护页面或 API 和退出；在同一浏览器访问另一个已接入 IAM 的系统，检查是否无需再次输入密码。说明已完成与未执行的验证。
```

## 前端直接接入：Vue 3、Angular 或 React

```text
请检查当前 Vue 3、Angular 或 React 项目，为其接入 IAM 单点登录。
IAM 地址：https://iam.xxx.com

1. 已有登录页面则增加“SSO 登录”按钮；没有则新增登录页面，点击后跳转 IAM。
2. 使用适合当前框架的成熟 OpenID Connect 类库，实现 Authorization Code + PKCE 登录和回调。
3. 前端按环境配置 IAM Authority、公开客户端 ID、回调地址、scope 和 API 地址，不配置客户端密钥；后端配置同一个 IAM Authority、API audience 和 scope，验证 Access Token。
4. 列出 IAM 中需要登记的独立 Public SPA 客户端、精确回调、scope、API resource，以及需要配置的跨域来源；缺少信息时使用占位配置并列出待提供的信息。
5. 验证登录、回调、受保护 API 和退出；在同一浏览器访问另一个已接入 IAM 的系统，检查是否无需再次输入密码。说明已完成与未执行的验证。
```
