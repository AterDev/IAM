# PT0006 客户端类型与 FastAPI 示例

- [x] [PD0006](../../UserStory/V1/PD0006-BffSamples.md) 管理 API 分别创建 SPA、Native、Web 和服务间调用客户端。前两者返回 204 无密钥，后两者返回 200，密钥历史各一条。
- [x] 机器客户端持授权范围调用 API 返回 200。公开客户端使用 client_credentials、关闭 PKCE 或填写后端退出地址均返回 400。未认证 API 返回 401。
- [x] 管理端生产构建通过。FastAPI 浏览器验证和 AOT 证据见 [PT0008](PT0008-SingleLogout.md)。未运行原生应用登录。
