# PT0012 管理台同源登录与内网 HTTP

对应 [PD0012](../../UserStory/V1/PD0012-AdminWebHttpLogin.md)。

- [x] 管理台保留 S256，兼容非安全上下文，捕获登录异常。移除 JS 星空并重做登录首页。
- [x] 首次登记相对路径，授权、错误回跳与注销均校验可信入口。已有登记不迁移，第三方仅接受完整地址。
- [x] 统一开发代理和发布访问方式，在 README 记录 wwwroot 同步和 K3s 外部 Issuer 配置。

## 验证

- 两份仓库的 ApiService、AppHost 构建、pnpm build、pnpm exec jest --runInBand 通过。每份 10 个套件、26 项测试，含 RFC 7636 PKCE 向量。前端仍有体积预算和 qrcode CommonJS 警告。
- 本机隔离 PostgreSQL 与 Edge 验证两份生产配置的 HTTP 入口。非安全上下文中完成密码登录、回调、换码、进入用户列表和注销。开发代理也已验证完整流程。检查 1440×900、390×844 登录页。
- 验证未配置 Issuer 时回退到实际监听地址，首次登记相对路径，修改后重启保留。错误来源、路径不符及第三方相对回调被拒绝。
- 未修改线上资源，未验证线上数据库。部署前确认已有客户端地址可用，并为 NodePort 显式配置外部 Issuer。
- 主仓库 Linux x64 Native AOT 发布成功。将产物和浏览器构建文件放入本地容器，Edge 实测 HTTP 登录、换码和注销通过。HybridCache 仍报 IL2026、IL3053、IL2104。未增加后端依赖、反射、DTO 或数据库迁移。
