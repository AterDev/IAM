---
name: test
description: 为 IAM 仓库选择、编写和运行当前实际配置的测试，并记录功能、API、前端和 Native AOT 验证证据。
---

# IAM 测试

先检查目标分支实际受版本控制的测试项目、package.json 与测试配置，再选择验证方式。不要从残留包版本或其他分支推断当前测试框架。

## 当前测试状态

- 当前 dev 分支没有受 Git 跟踪的 .NET 测试项目；旧的 xUnit 项目已按 PD0002 移除。Directory.Packages.props 中的 TUnit 与 Aspire.Hosting.Testing 是为未来重写保留的包版本，不表示当前已配置对应测试入口。
- 管理台 src/ClientApp/WebApp 使用 Jest，package.json 的 test 脚本运行 Jest，单元测试位于 src/app 下的 *.spec.ts。
- src/Services/FrontSampleService 声明了 ng test 脚本，但当前 angular.json 没有 test target，且没有受跟踪的 spec 文件；添加测试配置后再使用该脚本。
- AppHost 的 Testing 数据库名当前由 src/AppHost/AppHost.cs 设置为 IAM_test。未来增加集成测试或清理逻辑时，先从实际配置读取数据库名并精确验证目标，禁止触碰开发或生产数据库。

## 验证层级

- 纯静态规则、文档和链接：检查目标文件、相对链接和期望不变式；不启动 Aspire。
- Angular 管理台：在 src/ClientApp/WebApp 运行 pnpm exec jest --runInBand；按需追加 Jest 测试文件路径。生产构建使用 pnpm build。
- .NET 项目：当前没有可运行的 .NET 测试工程。若未来新增，先检查 csproj 与包版本，再使用该项目实际支持的 dotnet test 命令和过滤语法。
- ApiService Endpoint、JSON、授权、数据库或 AppHost：按变更风险选择实际 HTTP、数据库或 Aspire 验证；没有已配置的测试项目时，不声称集成测试已通过。
- Native AOT：AOT-sensitive 变更使用 native-aot 技能评估并执行与目标 RID 对应的 Release publish；需要时运行产物验证实际绑定、序列化和受影响行为。

## 编写测试

- 用可观察行为和期望结果命名。
- API 测试先断言状态码，再断言绑定、响应契约和持久化结果。
- 按风险覆盖认证、授权、验证、not-found/conflict、重复请求和破坏性操作。
- 对请求/响应 DTO、converter 或多态变化，覆盖真实 JSON 输入输出；不要只直接调用 handler。
- 高风险回归或明确 TDD 任务先让测试以预期原因失败，再实现并通过。
- 不留无意义断言、注释断言或恒通过占位测试。AppHost smoke test 只证明启动，不证明 Endpoint 或 AOT 正确。

## 失败分类与完成证据

保留首个有意义异常，区分编译/发现、容器或资源 readiness、数据库/认证/清理、业务回归、AOT/Trim/RDG warning 或 publish、运行时序列化/绑定、断言通过后的清理失败。不能增加 retry、弱化断言或抑制未知 warning 制造绿灯。

每项证据记录场景/风险、测试层、精确命令、结果和未覆盖范围。“测试存在”“普通 build 通过”都不能代替相应测试或 AOT publish 通过。
