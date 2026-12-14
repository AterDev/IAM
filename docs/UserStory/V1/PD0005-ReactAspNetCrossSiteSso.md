# PD0005 Angular 与 ASP.NET Core 单点登录

新项目接入设计见 [授权码 + PKCE](../../Development/V1/AngularAspNetSso示例接入与验证.md)。

- REQ-001 Angular 作为公开客户端直接向 IAM 换取令牌，API 使用 JwtBearer 独立鉴权。
- REQ-002 首页及未登录标签页恢复焦点时静默检查 IAM 会话，需要交互时用户点击 SSO 登录，退出后回到本地退出页。分别验证 IAM 会话和旧令牌的有效性。

ASP.NET Core 使用 JwtBearer 校验 sample_api 受众和范围，用户请求还需查询 IAM 会话状态。运行验证见 [PT0008](../../Development/V1/PT0008-SingleLogout.md)。
接入指南要求刷新及深层链接等待身份初始化，再检查路由权限。静默授权后仅恢复站内目标，无权限返回 403。
