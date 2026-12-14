# PD0006 客户端类型与 FastAPI 示例

管理后台应支持 SPA、Native、Web 和服务间调用。前两者为公开客户端，后两者使用机密客户端。服务间调用没有用户会话。只有交互式客户端发起授权码流程。

FastAPI 使用 Authlib、客户端密钥和 PKCE S256，服务端保存令牌，浏览器通过会话 Cookie 访问 Jinja2 页面。具体配置见 [FastAPI 示例](../../../src/Services/FastApiSampleService/README.md)。
