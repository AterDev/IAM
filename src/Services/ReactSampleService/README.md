# React SSO 示例

这是一个独立的 React + Vite 前端示例，使用 `oidc-client-ts` 通过 IAM 的 Authorization Code + PKCE 登录。

默认配置：

- IAM Authority：`https://localhost:9900`
- API：`https://localhost:9002`
- OAuth client：`ReactSampleClient`
- 回调地址：`http://127.0.0.1:4202/auth/callback`（实际运行时按浏览器访问地址取 `window.location.origin`）
- 登出回调：`http://127.0.0.1:4202`
- Scope：`openid profile email ReactSampleAPI`

可以通过 `VITE_IAM_AUTHORITY`、`VITE_API_URL` 和 `VITE_CLIENT_ID` 覆盖默认值。登录成功后令牌保存在浏览器 localStorage，页面会用 access token 调用 `/api/protected`。

在另一个站点已登录 IAM 时，打开本示例会通过顶层 OIDC 重定向复用 IAM 会话，通常无需再次输入账号密码。两个站点仍各自保存自己的令牌和 OAuth client，不共享 token。

开发命令：

```bash
pnpm install
pnpm build
pnpm start
```
