# PD0010 Windows AD 域账号登录

V1 · in-progress · [实施计划与验证记录](../../Development/V1/PT0010-ActiveDirectory.md)

## 目标与接入方式

面向只有 Windows AD DS 的企业。统一页保留一个“域账号登录”入口。ApiService 使用 Microsoft System.DirectoryServices.Protocols 11.0.0 直连域控，无需额外身份网关或 Linux 加域。两个候选库已由用户在真实域验证，本轮移除 Novell。下游应用仍使用 IAM 的 OIDC 会话，浏览器不自动提交桌面凭据。

## Linux 运行镜像要求

无论使用 LDAPS 还是明文 LDAP，ApiService 都需要在运行时加载 OpenLDAP 客户端库。Native AOT 自包含发布不会自动打包这些系统库。未启用 AD 域登录的部署可跳过本节。

1. 基于当前 Ubuntu Resolute 镜像构建自定义基础镜像。以下 Dockerfile 仅用于制作基础镜像。

   ```dockerfile
   FROM mcr.microsoft.com/dotnet/runtime-deps:11.0-resolute
   RUN apt-get update \
       && apt-get install -y --no-install-recommends libldap2 \
       && rm -rf /var/lib/apt/lists/*
   ```

2. 将基础镜像推送到发布环境可访问的仓库，把 [PublishIAMImage.ps1](../../../scripts/PublishIAMImage.ps1) 中的 `ContainerBaseImage` 改为该镜像地址，再发布 IAM。若使用 Chiseled 镜像，需在构建阶段引入兼容的运行库及其依赖，不能在 Chiseled 阶段执行 `apt-get`。
3. 对上述 Ubuntu 方案，使用实际发布标签检查最终镜像。以下示例使用本地默认标签，输出应包含 `install ok installed`。

   ```sh
   docker run --rm --entrypoint dpkg-query niltor/iam:latest -W -f='${Status}\n' libldap2
   ```

4. 使用默认 LDAPS 时，确保最终镜像信任域控证书的签发 CA。按下节完成真实域登录，验证绑定、查询和 IAM 会话创建。若创建 `LdapConnection` 时出现 `TypeInitializationException`，检查内部异常是否提示缺少 `libldap` 或其依赖。

## 在企业环境试用

1. 新部署使用空库，ApiService 启动时由 DatabaseInitializationWorker 执行 Init，其中已包含 Users.Position 和 OrganizationUsers.IsAdSynced。旧库需先备份并另行校准迁移基线。确认 IAM 所在机器能解析域控完整 DNS 名且能访问所选端口。Windows 使用系统 LDAP 库，Linux 发布镜像必须提供 OpenLDAP 运行库，例如 Ubuntu 的 libldap2。仅客户端电脑加域不能配置服务器信任。
2. 在 ApiService 环境配置中合并以下示例，替换域名、域短名和域控主机名。三个名称必须属于同一域，Server 不带协议或端口。仓库默认关闭登录和自动建号，首次建号测试需同时开启。

```json
{
  "Authentication": {
    "ActiveDirectory": {
      "Enabled": true,
      "AutoProvision": true,
      "DomainId": "corp.example.com",
      "NetBiosName": "CORP",
      "Server": "dc01.corp.example.com",
      "EnableTLS": true,
      "Port": null,
      "TimeoutSeconds": 5
    }
  }
}
```

3. 选择传输方式后重启服务。环境变量示例为 `Authentication__ActiveDirectory__EnableTLS`。超时为 1–30 秒。明确填写的 Port 优先，旧配置若固定 636，改用明文时必须同步删除端口、设为 null 或改为 389。

| EnableTLS | 默认端口 | 行为 |
| --- | --- | --- |
| true 或省略 | 636 | 使用 LDAPS，服务器应信任域控证书链，主机名必须匹配。证书、连接或认证失败均不会自动重试明文。 |
| false | 389 | 直接使用明文 LDAP Simple Bind，不使用 StartTLS。域密码与查询结果可能被截获或篡改。仅在已有隔离和加密保护的受控链路评估。 |

浏览器到 IAM 的 HTTPS 不能保护 IAM 到域控的明文流量。企业[LDAP 签名策略](https://learn.microsoft.com/en-us/troubleshoot/windows-server/active-directory/enable-ldap-signing-in-windows-server)可能拒绝明文绑定。优先按[微软文档](https://learn.microsoft.com/en-us/windows-server/identity/ad-ds/configure-ldap-signing-certificates)部署证书。两种模式都只显式 Bind 一次，错误码 49 直接拒绝。

4. 检查匿名 `GET /api/Site/configuration` 返回 `{"adLoginEnabled":true}`。该值表示功能开启且配置通过基本校验，不能证明域控在线。通过应用发起登录或访问 `https://localhost:9900/Account/Login`，选择“域账号登录”。旧的 `?ad=microsoft` 地址仍可访问，旧 Novell 地址已关闭。
5. 用短域用户名登录，例如 `alice`。当前允许 1–20 个字母、数字、点、下划线或连字符，不含域前缀或 UPN。首次建号需要唯一且非空的 mail。验证显示名和描述，再修改目录资料并重新登录，检查同一用户更新。账号或密码错误测试须遵守企业锁定策略。

## 目录属性映射

| AD 属性 | IAM 使用方式 |
| --- | --- |
| sAMAccountName | 用于域登录、绑定结果校验和 AdUserName。 |
| objectGUID | 与域名一起确定稳定绑定。 |
| mail | 首次建号使用 Email，后续资料同步不改邮箱。 |
| title | 写入可空 Position（256），沿用非空资料同步规则。 |
| distinguishedName | 只取 OU，从根到叶按父节点和名称复用或创建组织。用户直属最末级 OU。 |
| displayName、description | 对应可空 DisplayName（256）与 Description（4000）。建号和重新登录时同步非空值，缺失或空白时保留已有资料。用户列表和详情 DTO 只读返回。 |
| mailNickname、employeeID | UserName 优先采用去除首尾空白的 mailNickname，其次采用 employeeID 字符串，保留前导零。均为空时兼容回退 sAMAccountName。NormalizedUserName 使用最终用户名的大写形式。 |

例如 `CN=Alice,OU=平台组,OU=研发,OU=总部,DC=corp,DC=example` 对应“总部 → 研发 → 平台组”。根节点 Level 为 0，Path 记录逐级组织 ID。按同一父级下的名称匹配，其他分支同名节点独立。每次登录只同步当前用户的路径，未分配手工主组织时新增的 AD 成员关系标为主组织。

调岗或明确迁出全部 OU 时移除旧的 AD 自动关联，保留旧组织节点和手工关系。目标已有手工关联则直接复用，不改变其来源。DN 属性缺失时读取结果条目 DN，两者均缺失时跳过组织同步。

## 需求与验收

| 需求 | 验收场景 |
| --- | --- |
| REQ-001 Linux Native AOT | SC-001 linux-x64 产物通过 Microsoft 库完成 Bind、Search 和 IAM 会话创建。 |
| REQ-010 用户名映射 | SC-010 按别名、工号、域账号顺序取值。别名变化保留用户 ID；重名拒绝登录，不自动降级匹配其他账号。 |
| REQ-009 职位和组织同步 | SC-009 首次登录建树，后续登录不重复建组织和成员。调岗只更新 AD 自动建立的关系，保留手工成员关系，不自动授予角色。 |
| REQ-002 网站配置 | SC-002 关闭或基本配置不全时隐藏域入口并拒绝域登录，原登录表单仍可用。公开接口只暴露布尔值，禁止缓存。 |
| REQ-003 统一登录入口 | SC-003 单一域入口保留应用返回地址和防伪校验。失败不回显密码，已移除的库不可调用。 |
| REQ-004 首次建号 | SC-004 允许建号时创建用户和唯一绑定，实际用户名来自域。重复或并发请求不得创建重复身份。关闭建号时拒绝未绑定身份。 |
| REQ-005 身份延续 | SC-005 同一身份改名且无冲突时保留 User.Id，重建的同名域用户不得接管原用户。缺少必需属性、同名或邮箱冲突时拒绝自动合并。 |
| REQ-006 账号安全 | SC-006 域专用用户不能使用本地密码或密码重置。拒绝锁定、已删除的账号或绑定，启用 IAM MFA 时验证完成前无正式会话。无默认管理员角色。 |
| REQ-007 故障与退出 | SC-007 密码错误、证书名称不匹配、超时、域控不可用均拒绝访问。IAM 退出延续原会话撤销流程。域账号禁用不会自动终止既有 IAM 会话。 |
| REQ-008 资料同步 | SC-008 用相同身份重新登录时更新变更的显示名、描述，原账号和其他属性不变。 |

## 设计边界

- `/Account/Login` 由 ApiService 的 BrowserHtml 渲染，与匿名 API 共享服务端开关。Angular 客户端可通过 `ApiClient.site.getConfiguration()` 查询。管理台原授权发起页仍跳转到统一页，避免在应用端另收一遍凭据。
- `POST /Account/AdLogin` 使用原防伪令牌、每来源 IP 每分钟 10 次限流和固定认证方式。请始终通过 HTTPS 访问 IAM。服务端短暂处理域密码，不持久化或写入日志。使用固定 NetBIOS 域和短账号绑定，再按域 DNS 名构造搜索基准，限定当前域、单一人员条目并校验返回名称。
- User.AdDomainId 保存大写域 DNS 名，AdUserName 保存 sAMAccountName，UserName 按上表独立映射。现有本地用户两个域字段均为空。UserLogin 使用统一 ActiveDirectory 提供方，ProviderKey 为规范化域名、零分隔符与 [objectGUID](https://learn.microsoft.com/en-us/windows/win32/ad/naming-properties) 的 SHA-256 十六进制值。域名变化前需规划绑定迁移。
- 首次建号须有可信且唯一的 mail。User 和 UserLogin 在事务中写入。单域下对有效 AdUserName 设置唯一索引，沿用邮箱与外部绑定唯一约束。保留本地用户名普通索引，跨入口并发同名风险需单独验证。同步 OU 不授予额外角色，不执行全域批量导入。
- 关闭 Enabled 并重启即可关闭新域登录。保留绑定、迁移和域用户本地密码限制。必要时撤销已有会话。回退旧应用前确认不会重新开放这些账号的本地密码重置。

跨项目复用参见 [Microsoft LDAP AI 提示词](../../Development/V1/Microsoft-LDAP.md)。其中包含目标项目应执行的验收要求，当前项目验证范围见 PT0010。
