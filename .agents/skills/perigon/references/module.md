# IAM 业务模块边界

当前后端业务按模块放在 `src/Modules/IAMMod` 与 `src/Modules/UserCenterMod`。模块内通常包含 Managers、Models、Services 和根目录的 InitModule.cs；模块项目由 ApiService 引用。

- Endpoint group 位于 `src/Services/ApiService/Endpoints`，只处理 HTTP 路由、绑定、授权、验证和结果。
- 业务流程与数据访问放在对应模块 Managers；模块专属 DTO 放在 Models/{Entity}Dtos，每个类型单独一个文件。
- 模块初始化通过根目录 InitModule.cs 提供；ApiService 的 DatabaseInitializationWorker 在 schema migrations 完成后调用这些入口。
- 源码生成器负责 Manager、模块初始化委托和 Endpoint group 的接线；检查项目现有注册方式，不再引入程序集扫描或重复手工注册。
- 新增业务模块时同步建立 csproj、ApiService 项目引用和模块注册入口，并按实际需求调整实体、EF model、权限、OpenAPI 与客户端。
- 评估外部模块时检查目标框架、AOT/Trim、反射/动态依赖、数据库提供程序和宿主假设；安装成功只证明文件落地，不证明业务、授权、数据或 AOT 正确。
