# Microsoft LDAP 域登录实现

---

请在 [项目名称及路径] 实现 Windows Active Directory 域账号登录。目标运行环境为 [Windows 或 Linux 容器、.NET 版本、是否 Native AOT]，企业只有传统 AD DS 域控。先检查现有认证链路、用户表、外部身份绑定、会话、MFA、审计、数据库迁移和发布方式，再按项目规范完成代码、迁移、测试与配置文档。保留未提交的其他工作。不要提交真实域密码、密钥或环境专有地址。

## 架构

- 使用微软官方 NuGet 包 System.DirectoryServices.Protocols，版本与目标框架和项目依赖策略一致。仅在服务端运行，不需要部署身份网关、安装浏览器插件或让 Linux 加域。用户主动输入域凭据，不实现 Windows 桌面自动登录。
- 浏览器通过 HTTPS 访问统一登录页，服务端通过 LDAP 协议访问域控。保留原登录方式及现有 OAuth/OIDC 流程。复用项目已有的本地用户、登录会话、MFA、授权、审计和退出逻辑，不另建一套 Token 体系。
- 将配置、目录绑定查询、本地账号映射和 HTTP 页面分开。优先使用项目已有服务与静态类型，避免反射、动态代理和不必要的接口。

## 配置与页面

在 Authentication.ActiveDirectory 下增加以下选项，提供配置示例及环境变量写法。

- Enabled 默认 false。AutoProvision 默认 false，表示只允许已有域绑定登录。
- DomainId 为规范化域 DNS 名，例如 corp.example.com。NetBiosName 为该域短名，例如 CORP。Server 为同域域控完整 DNS 名，例如 dc01.corp.example.com。三者由管理员配置，禁止请求端改写。
- EnableTLS 默认 true。Port 可空，未配置时按 TLS 使用 636 或 389，显式端口优先。TimeoutSeconds 默认 5，允许 1–30 秒。
- 仅当开关开启且配置有效时，统一页展示一个“域账号登录”入口。匿名网站配置接口只返回 adLoginEnabled，禁用缓存。服务端在提交及完成 MFA 前再次检查开关。配置不完整时保留本地登录。
- 域表单只接受短域用户名和密码，POST 提交，使用现有防伪令牌、限速、返回地址白名单和安全 Cookie。禁止在 URL、日志、错误响应、审计或本地数据库中保存域密码。明确提示用户输入短账号，例如 alice。

## 一次请求只做一次认证

1. 拒绝空用户名、空密码、NUL、非法账号格式和超长输入。示例项目只允许 1–20 位字母、数字、点、下划线及连字符。若放宽规则，必须正确转义 LDAP 过滤器值。不要用邮箱前缀猜测账号。
2. 每次请求创建并释放独立 LdapConnection，使用固定域控和端口、NetworkCredential、AuthType.Basic、LDAP v3、AutoBind=false、ReferralChasingOptions.None。按 NetBiosName + 反斜线 + sAMAccountName 构造绑定名。设置操作超时，取消或超时后禁止继续建号或签发会话。同步 API 的等待取消不等于原生操作已中止，应限制并发与底层超时。
3. EnableTLS=true 时设置 SecureSocketLayer=true，严格验证服务器证书名称与可信 CA。禁止绕过证书校验。EnableTLS=false 才允许直接使用明文 LDAP Simple Bind，必须说明此模式会暴露域凭据，只能在企业批准且有额外加密保护的链路上使用。不要为兼容性降低域控安全策略。
4. 显式调用 Bind 一次。错误码 49 直接按凭据无效处理，禁止再次尝试其他用户名格式、协议或客户端。证书失败、超时、连接失败一律不降级，外部只返回安全提示，内部记录关联号及错误类别。
5. 成功后在同一连接查询。根据受信域名生成 Base DN，例如 DC=corp,DC=example,DC=com。限制搜索在本域，使用 DomainScopeControl，按 objectCategory=person、objectClass=user 及 sAMAccountName 精确查询，限制最多两条，只有唯一匹配才继续。读取 objectGUID 原始 16 字节、sAMAccountName、mailNickname、employeeID、mail、displayName、description、title、distinguishedName，验证返回的账号与输入一致。

## 用户映射与迁移

- 复用现有外部身份表。以规范化域 DNS 名与 objectGUID 组成稳定唯一键。参考实现使用大写域名、一个 NUL 分隔符、GUID 的 D 格式字符串，UTF-8 编码后计算 SHA-256 并转大写十六进制。确定后保持格式不变，不按邮箱、姓名或同名用户名自动绑定。
- AdUserName 使用 sAMAccountName。UserName 依次选择非空 mailNickname、employeeID、sAMAccountName，同步 NormalizedUserName。title 对应 Position。解析 distinguishedName 中的 OU，按根至叶复用或添加组织，关联直属组织并保留手工关系。
- 有绑定时复用原 User.Id。检查用户及绑定是否被锁定、删除或禁止登录，防止软删除过滤导致自动重建。若域账号改名，先检查重名再更新。非空 displayName、description、title 首次及后续登录时同步，缺失保留原值，无变化不写库。按数据库长度约束处理异常。列表及详情只读返回，不允许普通更新接口修改域绑定。
- 无绑定且允许自动建号时，在单事务创建用户和唯一绑定。遵循项目邮箱约束，若要求唯一邮箱则拒绝缺失或冲突，不编造邮箱。并发首登不得重复建号或产生孤立记录。禁止默认分配管理员权限。域专用账号不得通过本地密码、找回或重置密码绕过域认证。若本地哈希字段必填，使用不可知随机值按现有算法生成占位哈希，并明确限制密码路径。
- 数据迁移只新增必要字段和索引，核对模型快照、存量升级及回滚。保留域身份数据和本地密码限制，提供关闭开关与紧急撤销会话的办法。

## 验收与交付

- 用合成账号和隔离数据库验证两种传输模式、默认端口、自定义端口、错误码 49 仅一次绑定、证书错误无降级、超时、开关关闭、重复及并发登录、改名、资料更新、同名冲突、缺邮箱、软删除、MFA、登录回跳和注销。测试不得访问未授权的企业域控。
- 若部署 Linux，检查最终运行镜像包含 OpenLDAP 客户端库和企业 CA。例如 Ubuntu 26.04 检查 libldap2。不要用 SDK 镜像的依赖代替运行镜像验收。
