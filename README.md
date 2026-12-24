# IAM 身份与访问管理中心

基于 **.NET 11 / ASP.NET Core Minimal API / Perigon.PostgreSQL / Angular 22 / Aspire 17** 的集中式身份认证与授权中心，为多个业务系统提供统一的登录、授权、令牌签发与管理能力。

## 文档导航

- [IAM 功能清单](docs/Development/V1/IAM功能清单.md)
- [第三方应用接入与示例验证](docs/Development/V1/第三方应用接入与示例验证.md)
- [其他系统接入 IAM 的 AI 提示词](usage.md)
- [Angular + ASP.NET Core 接入设计](docs/Development/V1/AngularAspNetSso示例接入与验证.md)
- [FastAPI + Jinja2 示例](src/Services/FastApiSampleService/README.md)

## 项目作用

本项目旨在提供一个统一的 IAM（Identity and Access Management）中心，用于：

- 统一登录入口与单点登录（SSO）
- 对外提供 OAuth 2.0 / OIDC 标准协议能力
- 为前后端应用、移动端、设备端、服务端应用提供令牌签发与验证能力
- 管理用户、角色、组织、客户端、作用域与 API 资源
- 提供会话审计、安全追踪与后台管理能力

## 当前代码结构

- `src/AppHost`：Aspire 编排入口
- `src/Services/ApiService`：认证中心后端服务
- `src/ClientApp/WebApp`：Angular 管理后台

- `src/Services/FrontSampleService`：Angular SPA，直接使用 OIDC 授权码和 PKCE
- `src/Services/ApiSampleService`：ASP.NET Core JwtBearer 资源服务器
- `src/Services/FastApiSampleService`：FastAPI + Jinja2 服务端渲染示例
- `src/Modules/IAMMod`：IAM 领域模块（Manager、服务、初始化种子）
- `src/Definition/Entity` / `src/Definition/EntityFramework`：实体与持久化层
- `tests`：旧测试工程已移除，后续重构重建

### 新项目如何接入

两类应用都使用 OIDC 授权码 + PKCE S256。按项目架构选择 [AI 接入提示词](usage.md)。

| 架构 | 谁向 IAM 换取令牌 | 业务请求如何认证 |
| --- | --- | --- |
| Angular + ASP.NET Core API | Angular 公开客户端，无客户端密钥 | API 使用 JwtBearer 验证访问令牌 |
| FastAPI + Jinja2 | FastAPI 机密客户端，密钥仅在服务端 | 服务端验证会话 Cookie |

### AppHost 示例入口

| 应用 | 客户端 ID | 类型 | 登录回调 |
| --- | --- | --- | --- |
| [Angular + ASP.NET Core](https://localhost:4201/) | `AngularSampleClient` | Public / Spa | https://localhost:4201/auth/callback |
| [FastAPI + Jinja2](https://localhost:4301/) | `FastApiSampleClient` | Confidential / Web | https://localhost:4301/auth/callback |

Angular 使用 angular-auth-oidc-client 直接向 IAM 换取令牌，开发代理将 /api 转到 https://localhost:9101。仅 Angular 关联 sample_api 资源及同名范围。FastAPI 使用 Authlib，客户端密钥仅在服务端配置。两端都启用 PKCE S256。

AppHost 在本地开发时注入两个示例配置，IAM 在空库首次初始化时登记这两个示例客户端。首次启动前运行 `dotnet dev-certs https --trust`。开发密钥只用于本机。

本地开发专用普通账号为 `test` / `123456`，也可以用 `test@example.com` 登录。此用户没有管理角色。只在 Development 初始化示例账号，禁止在公开部署中使用该配置。

## 已实现的核心能力概览

### 协议与令牌服务

- OIDC Discovery：`/.well-known/openid-configuration`
- JWKS：`/.well-known/jwks`
- 授权端点：`/connect/authorize`
- 令牌端点：`/connect/token`
- 自省端点：`/connect/introspect`
- 撤销端点：`/connect/revoke`
- 登出端点：`/connect/logout`
- 当前会话检查：`GET /connect/session-status`，使用 Bearer Access Token
- UserInfo：`/connect/userinfo`。返回 `sub`，授权 `profile` 后可读取 `name`、`preferred_username`、`userName`、`adUserName`、`displayName`、`position`、`description`、`roles`、`organizations`，授权 `email` 后可读取邮箱。缺失值省略。[字段兼容说明](docs/UserStory/V1/PD0017-UserInfo.md)
- 用户访问令牌与 ID Token 只使用 `roles` 角色名数组，单角色和多角色保持数组格式。UserInfo 中的角色与组织则包含 `id`、`name` 和 `identifier`。标识分别取规范化角色名与组织路径。
- 使用用户访问令牌请求 `GET /connect/permissions`，可获取当前用户在各应用中的权限码。[分组格式与示例](docs/UserStory/V1/PD0018-AccessManagement.md)

### 登录与退出

首次访问示例首页，应用使用 `prompt=none` 检查 IAM 会话。没有会话时显示“SSO 登录”按钮。登录任一系统后，打开另一系统即可自动进入，已打开的 Angular 登录页在重新获得焦点时也会检查。两个自有示例已预授权，不显示授权确认。退出后停留在退出页，再次登录需要重新验证身份。详见[双向验证](docs/Development/V1/PT0008-SingleLogout.md)。

在管理后台的应用管理中分别登记登录回调、退出返回和后台退出通知地址。后台通知地址必须使用 HTTPS，并与某个登录回调同源。IAM 按客户端登记发送通知。完整示例见 [接入指南](docs/Development/V1/第三方应用接入与示例验证.md)。

两个系统均可发起 RP-Initiated Logout。IAM 通过 [OIDC Back-Channel Logout](https://openid.net/specs/openid-connect-backchannel-1_0.html) 通知 FastAPI。ASP.NET Core 验证 JWT 后，在请求时查询 IAM 的 /connect/session-status，注销后的 JWT 会被拒绝。Angular 在窗口重新获得焦点或 API 返回 401 时更新页面。详见[退出流程图](docs/Development/V1/第三方应用接入与示例验证.md)。

通知发送失败时 IAM 记录日志并完成自身退出。示例没有持久化重投队列，接收端不可达时，其会话可能保留到过期。生产部署应监控投递失败并安排重试。

已打开的页面在恢复焦点或访问后端时同步会话状态。只做离线验签的 API 无法感知已签发 JWT 的即时撤销。

## 本地构建与验证

开发环境启动 ApiService 后访问 [Swagger UI](https://localhost:9900/swagger)，对应 [OpenAPI JSON](https://localhost:9900/openapi/v1.json)。

使用 .NET SDK 11.0.100、Aspire 17.0.0、Perigon.PostgreSQL 0.4.3 和 SourceGeneration 1.1.5。运行 `dotnet tool restore` 恢复同版本的 PostgreSQL 迁移工具，再运行 `dotnet build IAM.slnx`。可用 `pwsh ./scripts/Migrations.ps1 List` 检查迁移清单。

管理前端使用 Angular 22.3.0、TypeScript 6.0.3 和 pnpm 10.33.2。Node.js 版本范围见 `src/ClientApp/WebApp/package.json`。在该目录运行 `pnpm install --frozen-lockfile` 和 `pnpm build`。

`src/Services/FrontSampleService` 使用相同的 Angular、TypeScript 和 pnpm 版本，可用同样的命令构建 OIDC 示例。

Angular 示例在 `src/Services/FrontSampleService` 中运行 `pnpm install --frozen-lockfile`、`pnpm build`，由 AppHost 与 ApiSampleService 一起启动。

## 管理台同源部署与内网 HTTP

管理台页面、`/connect`、`/Account`、`/.well-known` 和 `/api` 由同一个浏览器入口提供。先构建前端，再发布后端。仓库的 `scripts/PublishIAMImage.ps1` 已包含同步步骤。手动发布时，在仓库根目录运行以下命令。

```powershell
Push-Location src/ClientApp/WebApp
pnpm install --frozen-lockfile
pnpm build
Pop-Location
New-Item -ItemType Directory -Force src/Services/ApiService/wwwroot | Out-Null
Copy-Item src/ClientApp/WebApp/dist/browser/* src/Services/ApiService/wwwroot/ -Recurse -Force
```

发布前确认 `src/Services/ApiService/wwwroot/index.html` 存在，避免多嵌套一层 `browser`。再按目标环境发布 ApiService 并更新镜像。

### K3s NodePort 示例

假设浏览器访问 `http://172.16.234.60:9999`，容器监听 8080。保留现有 Service 和数据库配置，给 Deployment 的容器设置以下环境变量。

```yaml
env:
  - name: ASPNETCORE_URLS
    value: "http://+:8080"
  - name: Authentication__Issuer
    value: "http://172.16.234.60:9999"
```

Issuer 使用浏览器访问的完整站点地址，不带 `/auth/callback`。HTTP 入口在 Production 下也不会强制跳转到 HTTPS。非安全上下文中前端仍使用 PKCE S256，但 HTTP 无法加密密码和令牌，只宜用于受控内网。

直接运行且未设置 Issuer 时，服务在 Kestrel 绑定后获取实际协议、主机和端口。通配监听优先选有网关的活动网卡的 IPv4 地址。容器无法从内部监听地址推断 NodePort，多网卡、反向代理或端口映射环境应显式设置 Issuer。

首次创建 `AdminWebClient` 时只登记登录路径 `/auth/callback` 和注销路径 `/`。管理台通过 IAM 自身的 OIDC 服务登录，授权和换码使用相同的完整回调地址。服务端按可信入口精确核对地址，第三方应用仍须登记完整地址。升级不迁移已有应用，重启不覆盖管理员修改。若旧库只登记了其他地址，请在切换入口前手动调整登记值。

### 本地开发

AppHost 自动分配管理台端口，Angular 开发服务器代理认证与 API 请求。AppHost 将管理台入口注入 `Authentication__AdminOrigin`，保留示例客户端使用的 API 签发地址。普通同源部署无需配置 AdminOrigin。

单独运行时，将后端 `Authentication__Issuer` 设为浏览器访问的 Angular 入口。前端设置 `IAM_API_PROXY_TARGET` 为后端实际监听地址，可通过 `PORT` 指定开发端口，在 `src/ClientApp/WebApp` 运行 `pnpm start`。代理仅用于本地开发。

## 容器部署（外部 PostgreSQL / 缓存）

此模式下：

- API 启动时自动执行数据库迁移与初始化
- **数据库与缓存由用户自己准备**
- **不要求使用 Docker Compose**
- 应用通过环境变量或挂载配置文件读取连接串

### 本地发布并验证镜像

在仓库根目录执行：

```powershell
pwsh ./scripts/PublishIAMImage.ps1 -Tag latest -Local
```

默认会完成以下步骤：

- 构建 Angular 管理后台并同步到 `ApiService/wwwroot`
- 发布 `ApiService` 容器镜像到本地运行时（.NET 11 Linux x64 Native AOT，保留本地化支持）
- 本地镜像名为 `niltor/iam:<tag>`

> 这一步由 .NET SDK 的 `dotnet publish /t:PublishContainer` 完成，不再依赖 `Dockerfile`、`docker build` 或 `docker push`。
> 发布需要 Linux x64 Native AOT 工具链。Windows 上可使用带 AOT 工具链的 Linux 构建容器。

### AD 域登录的镜像要求

启用 AD 域登录时，ApiService 的 **Linux 最终运行镜像** 必须包含 OpenLDAP 客户端运行库。当前 [发布脚本](scripts/PublishIAMImage.ps1) 使用的 `mcr.microsoft.com/dotnet/runtime-deps:11.0-resolute`（linux/amd64）默认缺少 `libldap2`。仅在 SDK 构建容器中安装该包无法满足运行要求。

发布前请按 [AD 域登录部署说明](docs/UserStory/V1/PD0010-ActiveDirectory.md#linux-运行镜像要求) 配置基础镜像并检查最终镜像。使用默认的 LDAPS 时，还需让容器信任域控证书的签发 CA。

### 使用本地镜像进行验证

先准备数据库与缓存容器，例如：

```bash
docker network create iam-test-net

docker run -d --name iam-db \
  --network iam-test-net \
  -e POSTGRES_USER=iam \
  -e POSTGRES_PASSWORD=iam_test_pwd \
  -e POSTGRES_DB=IAM \
  postgres:18.1-alpine

docker run -d --name iam-redis \
  --network iam-test-net \
  redis:7.4-alpine
```

使用同一 PostgreSQL 连接串和 `Authentication__Issuer` 启动 API 镜像；`ApiService` 会在数据库可用后自动执行迁移与初始化，无需单独运行迁移服务。
下面的 Issuer 是占位地址，部署时请替换为浏览器实际访问的站点地址。内网 HTTP 部署见上方 K3s 示例。

```bash
docker run -d --name iam-app \
  --network iam-test-net \
  -p 8080:8080 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e Authentication__Issuer="https://iam.example.com" \
  -e Components__Cache=Redis \
  -e ConnectionStrings__Default="Host=iam-db;Port=5432;Database=IAM;Username=iam;Password=iam_test_pwd;Include Error Detail=true" \
  -e ConnectionStrings__Cache="iam-redis:6379" \
  niltor/iam:latest
```

### 容器部署运行

请在应用运行前，确保已经准备好数据库与缓存，并且应用能够通过连接串访问到它们。

如果你希望通过配置文件管理生产环境参数，可以在宿主机准备一个 `appsettings.Production.json`，例如：

```json
{
  "Components": {
    "Cache": "Memory"
  },
  "Authentication": {
    "Issuer": "https://auth.xxx.cn"
  },
  "ConnectionStrings": {
    "Default": "Host=host.docker.internal;Port=5432;Database=IAM;Username=iam;Password=iam_test_pwd;Include Error Detail=true"
  }
}
```

然后把这个文件挂载到容器内：

```bash
docker run -d --name iam-app \
  -p 8080:8080 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  --mount type=bind,source=/opt/iam/appsettings.Production.json,target=/app/appsettings.Production.json,readonly \
  niltor/iam:latest
```

这样在生产环境里，`IAMMod.InitModule` 初始化 `AdminWebClient` 时会优先使用 `Authentication:Issuer`，例如：

- `https://auth.xxx.cn`
- `https://auth.xxx.cn/auth/callback`

如果不想挂载配置文件，也可以继续通过环境变量传入同样的值：

```bash
docker run -d --name iam \
  --add-host=host.docker.internal:host-gateway \
  -p 9000:8080 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e Authentication__Issuer="https://auth.xxx.co" \
  -e Authentication__DisplayName="YouName" \
  -e Components__Cache=Memory \
  -e ConnectionStrings__Default="Server=host.docker.internal;Port=5432;Database=IAM;User Id=niltor;Password=n0th1ngisNULL;" \
  niltor/iam:latest
```

> 数据库在宿主机上时，使用 `host.docker.internal` 作为对应的主机名，linux下可能要并添加 `--add-host=host.docker.internal:host-gateway` 参数。

如果使用 Redis，可追加：

```bash
-e Components__Cache=Redis \
-e ConnectionStrings__Cache="host.docker.internal:6379,password=your_redis_password"
```

### 启动行为

`ApiService` 启动后先应用 PostgreSQL 迁移，再按模块执行数据初始化（`IAMMod.InitModule` 初始化签名密钥、默认管理员、客户端和权限）。请确保数据库与缓存资源可用。示例以空 PostgreSQL 数据库为起点。

### 访问地址

默认容器端口为 `8080`，如果使用上面的示例命令，可访问：

- `http://localhost:8080/`
- `http://localhost:8080/openapi/v1.json`

### 日志查看

```bash
docker logs -f iam-app
```

首次初始化时，日志中会看到类似输出：

- `No active signing key found, generating initial key...`
- `Initial signing key generated: {KeyId}`

## Docker Compose 部署

项目通过 Aspire 的 Docker Hosting 集成提供 Docker Compose 发布支持，而不是维护手写的 `docker-compose.yml`。

当前 `src/AppHost/AppHost.csproj` 已启用 Docker Compose 环境资源，因此可以直接通过 Aspire CLI 生成和部署 Compose 工件。

### 生成与部署

在仓库根目录执行：

```powershell
aspire deploy
```

如果你只想先查看部署管线步骤，可执行：

```powershell
aspire deploy --list-steps --non-interactive
```

如果你只想生成发布工件而不实际启动部署，可执行：

```powershell
aspire publish
```

### 当前发布模型

- `ApiService` 作为对外主服务参与 Docker Compose 发布
- `AdminApp` 在发布期作为前端构建资源，产物注入到 `ApiService` 容器中
- 两个示例应用仅在 run mode 下参与编排，不进入发布输出

### 说明

- 发布时 Aspire 会生成 Compose 文件、环境变量模板和对应镜像构建步骤
- 发布模式必须在运行 AppHost 的环境中设置 `Authentication__Issuer` 为 IAM 的最终对外地址，AppHost 会将同一值用于令牌签发和验证。PowerShell 示例：

  ```powershell
  $env:Authentication__Issuer = 'https://iam.example.com'
  aspire publish
  ```

  本地 `aspire run` 使用 ApiService 的 HTTPS endpoint 自动配置 Issuer，无需设置此环境变量。
- 如果你后续需要自定义生成的 Compose 服务名、dashboard 或 compose 文件内容，可在 `AppHost` 中继续配置 `DockerComposeEnvironment`

Compose 默认使用 HTTP 8080 端口。单独运行容器时请配置 `Authentication__Issuer`。使用 Nginx 或 Traefik 终止 TLS 时，将 Issuer 设置为外部 HTTPS 地址，并确保受信任的代理正确转发请求协议。

## 初始化数据

应用首次启动并在数据库可用时，会在 `IAMMod.InitModule` 中自动初始化以下数据：

- 一个默认管理员账号
  - 用户名：`admin`
  - 密码：`Perigon.2026`
- 一个默认签名密钥（RSA）
- 默认作用域：`openid`、`profile`、`email`、`offline_access`
- 一个管理后台客户端：`AdminWebClient`
- “自定义 → 网站设置”菜单、管理员权限及默认网站配置。企业名称与 Logo 初始为空，保存后重启仍保留。
- AppHost 开发环境的两个示例客户端见[示例入口](#apphost-示例入口)

> 建议仅将默认管理员口令用于本地开发，首次登录后立即修改。

管理后台统一认证的详细默认客户端、回调地址和验证步骤见 [管理后台统一认证使用说明](docs/Development/V1/管理后台统一认证使用说明.md)。
