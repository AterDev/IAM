# Angular + ASP.NET Core API 接入设计

## 授权码 + PKCE S256

Angular 是公开客户端。ASP.NET Core 只作为资源服务器，独立验证每次 API 请求。IAM 的单点登录 Cookie 由 IAM 管理。

```mermaid
sequenceDiagram
    actor U as 用户
    participant A as Angular
    participant I as IAM
    participant S as ASP.NET Core API
    U->>A: 打开首页
    A->>I: prompt=none 和 code_challenge
    opt 无 IAM 会话
        I-->>A: login_required
        U->>A: 点击 SSO 登录
        A->>I: 交互式授权码请求
        U->>I: 验证身份
    end
    I-->>A: 回调返回 code 和 state
    A->>I: 使用 code 和 code_verifier 换取令牌
    I-->>A: ID Token 和 Access Token
    A->>S: Bearer Access Token
    S->>S: 验签并检查受众、有效期和权限
    S->>I: 持 Bearer Token 查询当前会话状态
    S-->>A: 会话有效才返回业务数据
```

## 配置与验收

1. 登记独立 Public / Spa 客户端，强制 PKCE S256。以本机端口为例，登录回调为 `https://localhost:4201/auth/callback`，退出返回为 `https://localhost:4201/?logged_out=1`。
2. 给 API 登记资源和业务 scope。Angular 请求该 scope，API 的 Audience 要匹配 IAM 实际签发的目标资源标识。不要用 ID Token 调业务接口。
3. 仅向受信任的来源开放所需跨域请求。限制第三方脚本并部署内容安全策略，降低页面脚本窃取令牌的风险。
4. 验证浏览器直接向 IAM 换取令牌且不发送密钥。无令牌、错误受众、已过期令牌应返回 401，缺少业务权限应返回 403。
5. 分别验证 IAM 退出、浏览器清理和旧令牌失效，见[退出流程](第三方应用接入与示例验证.md)。

AppHost 注册 AngularSampleClient，分配 openid、profile、email 和 sample_api。API 的 Audience 设为 sample_api。开发代理只负责转发 /api，令牌由 Angular 获取。验证见 [PT0008](PT0008-SingleLogout.md)。
