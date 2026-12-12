---
name: native-aot
description: 评估和验证 IAM ApiService 的 Native AOT、Trim、Request Delegate Generator、System.Text.Json、依赖与发布兼容性。用于新增或修改 endpoint、DTO、序列化、反射、动态代码、第三方包、EF 模型或发布配置；普通文档和无运行时影响的改动不使用。
---

# IAM Native AOT

当前 `src/Services/ApiService/ApiService.csproj` 启用 `IsAotCompatible` 与 `EnableRequestDelegateGenerator`；Release 配置启用 `PublishAot`、`SelfContained`，默认 RID 为 `linux-x64`。检查项目文件与目标 RID 后再发布，普通 Debug/Release build 不能代替 Native AOT publish 证据。

## 先判断影响

以下变化视为 AOT-sensitive：

- Minimal API 路由、handler 参数/返回类型、endpoint filter 或 metadata；
- 请求/响应 DTO、JSON converter、多态、泛型或运行时类型；
- 反射、表达式编译、`dynamic`、程序集扫描、运行时生成或动态加载；
- DI 自动发现、Options 绑定、EF 模型、资源/本地化；
- 新增/升级第三方包或修改 publish/Docker 配置。

仅注释、文档、静态资源或能证明不进入发布闭包的变化可记录 `AOT impact: not-affected`，说明依据后免于 publish。

## 实现约束

- Endpoint group 继承 `RestEndpointBase`，提供 `public static void MapEndpoints(IEndpointRouteBuilder)`，由源生成的 `MapEndpointGroups()` 注册。
- handler 优先具名 `public static` typed method；参数绑定来源和返回契约保持静态可分析。不要用反射扫描路由或运行时生成 handler。
- 业务和数据访问放 Manager/Service，endpoint 只处理 HTTP 边界、授权、验证和结果塑形。
- 使用稳定、明确的请求/响应类型。需要定制或多态 JSON 时提供可静态生成的 `JsonSerializerContext`/resolver，并在发布产物中验证真实序列化。
- DTO 与实体的转换遵循 `perigon` backend reference：由 AI 在对应 DTO/实体类型中编写显式方法；不引入对象映射包、映射代码生成器/工具或独立映射扩展。
- 引入反射或动态 API 前先检查对应 API 和依赖的 AOT/Trim 标注。优先源生成、显式注册和静态映射；不要靠随意添加 linker descriptor、`DynamicDependency` 或 warning suppression 掩盖未知可达性。
- 对确有依据的保留或抑制，记录目标成员、原因、可达性假设和回归验证。

