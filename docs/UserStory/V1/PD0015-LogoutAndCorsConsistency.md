# IAM 登出与跨域一致性

## 文档信息

- Iteration: `V1`
- Product Design: `PD0015-LogoutAndCorsConsistency`
- Status: `in-progress`

## 背景与目标

企业内网部署需要稳定的跨域访问默认值，以及登出后令牌立即失效。当前 IAM 的公共 CORS 策略和 IAM 模块策略可能互相覆盖，登出后的旧 access token 仍可能通过资源接口；浏览器端多个标签页同时刷新时还可能竞争一次性 refresh token。

## 范围

### 包含

- IAM 默认 CORS 行为和开发配置中的硬编码来源。
- IAM 会话登出对 access token、refresh token 和资源访问的失效语义。
- 管理台和 Angular OIDC 示例的存储、刷新串行与 RP-Initiated Logout 参数。
- SSO 登出流程中本地用户登出请求的移除。

### 不包含

- 企业生产环境的具体域名白名单规划。
- 新增 OIDC 端点或改变现有客户端登记数据模型。

## 角色与用户场景

- 内网管理员从任意受信任的企业来源访问 IAM 管理台和 OIDC 端点。
- 已登录用户在一个标签页登出后，使用旧令牌的其他标签页请求资源。
- 同一用户打开多个标签页，在令牌即将过期时同时触发刷新。
- SPA 用户执行 RP-Initiated Logout 并返回应用。

## 需求

### REQ-001 默认 CORS 允许内网来源

- 优先级：P1
- 验收场景：SC-001
  - Given 未配置 `Cors:AllowedOrigins`
  - When 浏览器从企业内网来源请求 IAM CORS 端点
  - Then 响应允许该来源、方法和请求头，不依赖某个写死的 localhost 地址

### REQ-002 登出立即撤销访问能力

- 优先级：P1
- 验收场景：SC-002
  - Given 用户持有登出前签发的 access token
  - When IAM 会话完成登出
  - Then 使用该 access token 访问受保护资源返回 401，且不能通过本地会话校验恢复访问

### REQ-003 OIDC 用户状态跨标签页共享

- 优先级：P1
- 验收场景：SC-003
  - Given 用户在一个标签页完成 OIDC 登录
  - When 刷新或切换到同源的另一个标签页
  - Then 该标签页读取同一用户状态和令牌存储

### REQ-004 刷新请求按页面和标签页串行

- 优先级：P1
- 验收场景：SC-004
  - Given 同页或多个标签页同时发现 access token 过期
  - When 触发 refresh token 请求
  - Then 同一页面只有一个刷新请求，多个标签页通过 `navigator.locks` 串行，后续请求使用最新令牌，避免轮换令牌重用检测冲突

### REQ-005 登出请求显式标识客户端

- 优先级：P1
- 验收场景：SC-005
  - Given SPA 发起 IAM RP-Initiated Logout
  - When 浏览器导航到 IAM 登出端点
  - Then 查询参数包含正确的 `client_id` 和已登记的回跳地址

### REQ-006 SSO 登出避免本地会话竞态

- 优先级：P1
- 验收场景：SC-006
  - Given SSO 会话已由 IAM 注销或正在注销
  - When SPA 执行退出
  - Then 不再调用本地 `/SystemUser/logout/{id}`，不会因 IAM 会话失效而产生未处理 401

### REQ-007 会话绑定令牌和授权码

- 优先级：P1
- 验收场景：SC-007
  - Given 用户令牌或授权码缺少 `sid`
  - When 服务端校验该凭据
  - Then 凭据被拒绝；仅带有显式 `gty=client_credentials` 的客户端凭据和 `gty=urn:ietf:params:oauth:grant-type:device_code` 的设备流令牌可跳过用户会话绑定

## 非功能要求

- 令牌撤销和会话校验必须保持现有租户、授权和审计边界。
- 会话校验每次按 `userId + sid` 查询数据库，活跃会话的 `LastActivityTime` 最多每 5 分钟写回一次；不得通过会话缓存接受已撤销会话。
- CORS 默认策略不得允许携带凭据的任意来源；现有 Bearer token 跨域请求保持可用。
- 前端刷新并发控制不得引入定时轮询或持久化明文以外的新敏感数据。

## 边界与异常

- 显式配置来源时，仍按配置执行并保留通配子域名选项。
- 历史设备刷新令牌若没有 `gty=urn:ietf:params:oauth:grant-type:device_code` 标记，按无效凭据处理并要求重新授权。
- 浏览器不支持 `navigator.locks` 时，刷新流程必须安全失败或回退到当前页单飞，不能并发重用旧 refresh token。
- 登出回跳地址不合法时沿用现有拒绝行为，不放宽客户端 URI 校验。

## 假设与依赖

- 企业内网使用 Bearer token，不需要 CORS cookie 凭据。
- IAM 会话状态和令牌撤销由现有 SessionValidationService、TokenManager 与资源鉴权链路完成。
- OIDC 示例继续使用 `angular-auth-oidc-client`，管理台使用现有 AuthService。

## 实现与验证边界

显式来源列表继续限制 CORS。授权码交换、刷新和资源请求检查会话，登出后仅本地验签的外部 API 仍需像 ApiSampleService 一样检查 IAM 会话。OIDC 示例沿用已登记的 scope，使用 IAM 返回的刷新令牌。浏览器不支持 Web Locks 时仅保证同页单飞。共享存储要求同源脚本可信。

构建、管理台 Jest 与策略检查通过。双向登出和 Linux Native AOT 验证待补，详见 PT0015。
