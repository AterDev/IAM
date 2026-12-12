# IAM 项目脚本

先检查 Git 跟踪的脚本、参数和实现再执行；不要引用其他模板的脚本名称，也不要把文档示例当作验证证据。

## 当前脚本入口

- `scripts/Migrations.ps1`：Perigon.PostgreSQL migration 工具入口。执行前确认当前连接、数据库目标与脚本参数；生成迁移后检查实际 diff。
- `scripts/GenSwagger.ps1`：OpenAPI/Swagger 辅助脚本。先检查目标服务、端点和输出路径，再决定是否运行。
- `scripts/PublishIAMImage.ps1`：IAM 镜像发布脚本。先核对镜像目标、容器工具、RID、配置和脚本清理的输出目录。
- `scripts/UpdateMenus.ps1`：管理台菜单维护辅助脚本。核实目标路由、权限与变更差异后再使用。
- `scripts/TestBffSso.cjs` 与 `scripts/TestFastApiAppHostSso.cjs`：本地示例 SSO 验证脚本。执行前阅读源文件，确认所需服务、端口、凭据及目标环境。

## 执行要求

- 所有脚本以仓库当前实现为准；运行前查看参数帮助或脚本内容，并确认外部目标及可能的删除、覆盖或部署动作。
- 数据迁移使用仓库内的 Perigon migrations 和 ApiService 启动迁移流程；schema 变更须检查 migrations 与 model snapshot。
- ApiService 的 OpenAPI 由服务配置生成；查阅脚本确认读取端点和保存文件的位置。
- AOT publish 以 `src/Services/ApiService/ApiService.csproj` 的配置为准。若脚本未覆盖目标 RID 或运行验证，不要将脚本成功等同于 Native AOT 发布产物验证。
