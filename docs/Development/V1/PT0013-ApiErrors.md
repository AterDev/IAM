# PT0013 接口错误提示
来源 [PD0013](../../UserStory/V1/PD0013-ApiErrors.md)

- [x] SC1 客户端、组织、角色权限、密码重置、MFA、授权策略和签发失败按业务分支返回原因。补齐双语消息，使用 Share 内嵌资源避免 AOT 查找卫星程序集失败。
- [x] SC2 GlobalExceptionMiddleware 处理请求格式、唯一键、外键、未处理异常。ModuleExtensions 中空错误页覆盖认证和限流，保留已有正文。临时中间件测试工程通过中英文各 11 例，含 400、401、403、404、405、409、413、415、422 正文保留、429、500 脱敏与追踪标识。
- [x] SC3 管理台 customer-http.interceptor.ts 兼容大小写及 OAuth 描述，修正重试错误覆盖。WebApp 下 pnpm exec jest --runInBand 通过 11 套 32 项，pnpm exec ng build --configuration development 通过。
- [x] SC4 AuthorizationManager 区分授权拒绝分支，TokenManager 先检查授权类型再加载密钥。Windows AOT 复测通过。

API 验证使用隔离的无数据库连接环境，未操作真实用户或租户。未执行真实数据库写入、并发约束和完整登录授权回归。无 DTO 或迁移变更。

验证记录（实现 4/4，Linux 发布验证受阻）
- dotnet build src/Services/ApiService --no-restore 通过，零警告零错误。
- dotnet publish src/Services/ApiService -c Release -r win-x64 --no-restore 通过，Microsoft.Extensions.Caching.Hybrid 报 IL2026、IL3053、IL2104。运行原生产物，zh-CN 和 en-US 各 7 次请求，确认未登录 401、错误 JSON 400、缺设备码 400、缺 grant_type 400、未知类型 unsupported_grant_type 400、数据库不可用时签发失败 500、媒体类型错误 415。该轮遗留的固定英文描述在 SC5 处理。
- dotnet publish src/Services/ApiService -c Release -r linux-x64 因 Windows 不支持跨系统原生编译而失败，需 Linux 环境复验。
- [x] SC5 统一主服务请求语言、错误描述和管理台请求头，扫描固定文案并验证双语 AOT 响应。

## 2026-12-18 SC5 双语响应复验（实现 5/5）

- 主服务 8 个 Endpoint 文件及 Browser、Manager、RestEndpointBase、WebExtensions、GlobalExceptionMiddleware 已检查。双语资源各 250 项，键集合一致。错误码和业务状态保持稳定，授权拒绝描述、外部登录失败、会话撤销、设备授权、管理操作和 ApiMessageDto 使用请求语言。页面普通文案和内部日志不在本次范围。
- 管理台 CustomerHttpInterceptor 发送当前界面语言，保留显式 Accept-Language。WebApp 下 pnpm exec jest --runInBand 通过 11 套 33 项，pnpm exec ng build --configuration development 通过。
- dotnet build src/Services/ApiService --no-restore 通过，0 警告 0 错误。dotnet publish src/Services/ApiService -c Release -r win-x64 --no-restore 通过，HybridCache 仍有 IL2026、IL3053、IL2104 警告。
- Windows 原生产物隔离运行，./scripts/TestApiErrorLanguages.ps1 -BaseUri http://127.0.0.1:52743 通过 8 种语言请求 × 7 个场景，涵盖简短和地区语言、权重、多语言回退、无请求头、400/401/404/415 及 OAuth 码。另以数据库不可用模拟签发失败，确认中英文 500 标题和详情。git diff --check 通过。
- 未执行真实数据库业务全路径或 Linux 原生复验，跨系统编译限制同上。
