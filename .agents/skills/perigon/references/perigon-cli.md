# Perigon CLI、MCP 与代码生成

## 先检查当前工具

本地工具 manifest 为 `.config/dotnet-tools.json`，其中 Perigon.PostgreSQL tools 固定为 0.4.3。若本地 CLI 不可用，按需运行 `dotnet tool restore`，再用 `dotnet perigon --help` 和目标子命令的帮助确认当前版本能力与参数。不要从旧模板猜命令。

Perigon 工具用于受支持的脚手架或生成任务，不代替 `dotnet build/test`、前端构建或 Aspire 生命周期管理。

## IAM 项目边界

当前仓库没有受 Git 跟踪的 `.config/perigon.config.toml`，不要依赖它判断项目类型或生成能力。业务代码位于 `src/Modules/IAMMod` 与 `src/Modules/UserCenterMod`，HTTP Endpoint 位于 `src/Services/ApiService/Endpoints`。新代码遵循 `perigon` 与 `minimal-api-aot-generation` skills。

使用任何生成能力前：

1. 读取本地工具 manifest 并检查该工具版本的实时帮助。
2. 检查会新增或覆盖的目标路径及生成器预期输出。
3. 生成后检查 diff、绑定、JSON、授权、查询边界、OpenAPI 与 AOT/Trim 兼容性。
4. 公开契约变化时同步管理台或示例客户端，并运行与影响面相符的验证。

不要把 MVC Controller 或其他 Perigon 模板生成结果当作 IAM Minimal API 实现。强制覆盖选项会替换文件，执行前先检查差异并确认目标。

## OpenAPI 与客户端

使用 `scripts/GenSwagger.ps1` 或其他工具前先检查实际参数、服务地址与输出路径。后端公开契约变化时，先更新并验证 API，再按项目当前方式生成或更新客户端；检查输出、OperationId、枚举描述和基础服务 diff。

## MCP

MCP 与 Studio 功能以当前安装的 Perigon CLI/MCP 实时帮助为准。只有确认已配置目标工具后才调用；工具可能直接改写项目文件，调用前检查目标，调用后检查 `git diff`。
