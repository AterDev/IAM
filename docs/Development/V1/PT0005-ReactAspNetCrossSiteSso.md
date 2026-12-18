# PT0005 Angular 与 ASP.NET Core

- [x] [PD0005](../../UserStory/V1/PD0005-ReactAspNetCrossSiteSso.md) Angular 使用 angular-auth-oidc-client 发起 Code + PKCE S256，公开客户端不接收密钥。API 使用 JwtBearer。
- [x] 前端生产构建通过，登录、API 和退出验证见 [PT0008](PT0008-SingleLogout.md)。
- [x] usage.md 补充路由守卫、刷新、静默授权和权限判断提示词。仅文档，未变更示例路由或 AOT 行为。
- [x] TASK-004（REQ-003，4/4）补充 [React SPA 与 MVC API 指南](../../../usage.md)。对照 ApiSampleService/Program.cs 核对认证配置、策略与会话检查，检查 JSON 和 git diff --check。仅文档，无 AOT 影响，未运行 React/MVC 联调。
- [x] TASK-005（REQ-004，5/5）重排 usage.md 三章，核对 Angular 示例，检查章节、框架表、JSON、本地链接和 git diff --check。仅文档，无 AOT 影响，未运行应用。
- [x] TASK-006（REQ-005，6/6）usage.md 增加后台配置与参数对照。核对应用表单、TokenManager.BuildAudienceClaims 和 FastAPI 环境变量。Python 检查章节、JSON、本地链接和变量名，git diff --check 通过。仅文档，无 AOT 影响，未做登录联调。
