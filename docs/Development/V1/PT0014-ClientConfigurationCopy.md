# PT0014 复制客户端接入配置

对应 [PD0014](../../UserStory/V1/PD0014-ClientConfigurationCopy.md)。

- [x] REQ-001 在列表操作列按需加载选中客户端，防止重复点击，离开页面取消订阅。
- [x] REQ-002 输出 JSON 接入信息，按字段筛选，保留原始回调配置。
- [x] REQ-003 处理详情错误、可选数据缺失和剪贴板拒绝，提供手动复制与双语反馈。

## 验证

2026-12-18 在 src/ClientApp/WebApp 执行 pnpm build 成功，保留初始包预算及 qrcode CommonJS 警告。pnpm exec jest --runInBand 通过 12 套、37 项测试，其中 4 项覆盖本次功能。Edge 使用生产构建及模拟 HTTP 接口、剪贴板验证第二行取数、密钥历史排除、复制及手动回退，未连接线上 API。仅修改 Angular 和文档，无后端契约、迁移或 Native AOT 影响。

- Edge 首次验证发现 NG0200。静态词典通过 HttpBackend 加载，避免语言拦截器和 TranslateService 循环依赖；API 仍经拦截器处理。重新构建、测试及浏览器复验通过。
