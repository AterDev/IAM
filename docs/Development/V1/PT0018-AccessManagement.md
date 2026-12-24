# 管理台与应用授权
[PD0018](../../UserStory/V1/PD0018-AccessManagement.md) · done 6/6

- [x] TASK-001 REQ/SC-001 用户管理端到端变更
- [x] TASK-002 REQ/SC-002 角色检索、授权页与组织树
- [x] TASK-003 REQ/SC-003 JWT、UserInfo 及客户端模型
- [x] TASK-004 REQ/SC-004 分组权限与授权边界
- [x] TASK-005 REQ/SC-005 补充 usage.md 第 5 章，对照签发代码、UserInfo 和权限 DTO 校对字段，解析三段 JSON 并检查跨示例关联。仅文档，无 AOT 影响。
- [x] TASK-006 REQ/SC-006 统一角色声明。签发端只输出 roles 字符串数组，ASP.NET Core 使用默认映射，UserContext 仅读取 ClaimTypes.Role。管理台直接读取 roles。

验证覆盖 WebApp Jest、构建、ApiService 构建、Native AOT 发布与契约检查。

## 2026-12-22 实现与验证

- TASK-001 UserManager、ManagementEndpoints、user/list、edit、role-assign、detail 和生成客户端同步。角色编辑与资料更新同事务。批量仅新增缺少的关系并写审计。
- TASK-002 RoleManager 搜索名称和描述，role/permissions 改用标准列表并修正客户端切换后的标题。organization/list 处理缩进、圆点、对齐和折叠。
- TASK-003 OAuthService、TokenManager 和 JwtService 统一签发 `roles` 字符串数组，移除 `ClaimTypes.Role` 及其 URI 形式的重复角色声明。ASP.NET Core JWT Bearer 消费端使用默认声明映射，UserContext 从 `ClaimTypes.Role` 读取角色，DiscoveryManager 按 profile 读取角色与组织。
- TASK-004 PermissionManager 复用有效权限并按应用分组，OAuthEndpoints 从当前身份取用户，ApiJsonSerializerContext 注册静态类型。无数据库迁移。
- WebApp 下 pnpm exec jest --runInBand 通过 15 套 48 项，pnpm build 通过，保留初始包预算与 qrcode CommonJS 警告。临时 Edge Playwright 脚本用模拟数据验证组织树下拉、批量请求、编辑回显、展开折叠与客户端切换。
- dotnet build src/Services/ApiService/ApiService.csproj --no-restore -m:1 -v:q 通过。临时 .NET 契约检查覆盖零、单、多角色签发、分组去重、profile 范围和拒绝客户端凭据。
- dotnet publish src/Services/ApiService/ApiService.csproj -c Release -r win-x64 --self-contained true --nologo -m:1 -v:q 通过。消除 MinLength 裁剪告警，保留 HybridCache IL2026、IL3053、IL2104。未发布 linux-x64。
- 原生产物连接独立 WSLC PostgreSQL 18 的 IAM_test 和内存缓存。首轮组织查询暴露 Nullable<Guid>.Value 原生调用错误，改为模式匹配后重新发布。临时 node iam18-live.cjs 与 node iam18-limited.cjs 通过登录、双令牌 roles、profile 有无、角色与组织、分组权限、匿名 401、大小写模糊搜索、组合筛选、空结果、批量追加保留、角色替换与清空、无效 ID、空请求和失败后资料保持。已停止隔离服务。未执行并发写入压力测试。

2026-12-22 · TASK-005 补充 IAM.SELF 默认受众说明。使用独立 PostgreSQL 18 实测用户访问令牌 aud、资料与权限查询和会话撤销。仅文档补充，无新增 AOT 影响。

## 2026-12-23 · TASK-006 统一角色声明

- OAuth 与管理台直登统一使用 OAuthService。实测直登原来未读取 Authentication:Issuer，导致缺少 iss 并返回 401，改用统一签发后验证通过。保留用户标识和会话字段。通用 JwtService 两种签名路径均使用 roles 数组。
- IAM 只签发 `roles` 数组。ASP.NET Core JwtBearer 使用默认声明映射，UserContext、ServiceDefaults 和 ApiSampleService 通过 `ClaimTypes.Role` 读取角色。WebApp 与 Angular 示例读取令牌的 `roles` 原始数组，FastAPI 展示经 Authlib 校验的 ID Token 角色。UserInfo 的对象数组保持不变。
- WebApp 和 FrontSampleService 各执行 pnpm build 通过，WebApp 的 pnpm exec jest --runInBand 通过 15 套 48 项。FastAPI 临时模拟 Authlib 回调，验证空、单、多角色及字符串、对象数组两类非预期输入的 API 响应和模板渲染。node --check scripts/TestSso.cjs 通过，未运行完整跨站 SSO。
- ApiService 和 ApiSampleService 各执行 dotnet publish src/Services/<项目名> -c Release -r win-x64 --self-contained true --nologo -m:1 -v:q 通过。ApiService 保留 HybridCache IL2026、IL3053、IL2104。未发布 linux-x64。
- 临时 node roles-live.cjs 连接 Windows 原生 ApiService、隔离 PostgreSQL 18 IAM_test 与内存缓存。授权码登录和刷新均验证 Access Token、ID Token 只有 roles 字符串数组，UserInfo 保持对象数组。直登后 /api/admin/me 返回 200。访问 /api/Roles/all 时空角色、一个或两个普通角色均为 403，普通角色加管理员角色为 200。测试环境已停止。

- 2026-12-23 默认映射复验。临时 .NET 程序用 JwtBearerOptions 默认处理器验证 roles、sub、email、scope 和 IsInRole，UserContext 忽略未经映射的原始 roles。ApiService 与 ApiSampleService 重新发布 win-x64 Native AOT 成功。隔离 PostgreSQL 18 上重跑 node roles-live.cjs，登录、刷新、UserInfo 和角色授权 403/200 均通过。示例 API 仅验证发布。
