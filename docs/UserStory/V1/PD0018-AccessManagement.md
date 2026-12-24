# 管理台与应用授权

[实施计划](../../Development/V1/PT0018-AccessManagement.md)

- REQ-001 / SC-001 管理员可以按角色、组织树和模糊关键字筛选用户，批量追加多个角色，编辑单个用户时可调整角色集合，详情包含职位等资料。
- REQ-002 / SC-002 角色支持模糊搜索，授权页用标准 Material 列表选择应用。组织树无列表圆点，图文对齐并能展开、收起。
- REQ-003 / SC-003 用户访问令牌和 ID Token 默认携带 roles 数组，值沿用已有角色名。UserInfo 的 profile 范围返回 roles 和 organizations，元素包含 id、name、identifier，标识分别为规范化角色名和组织路径。组织移动后路径可变，稳定关联用 id。
- REQ-004 / SC-004 GET /connect/permissions 仅查询当前用户，按 clientId 返回 menus、buttons、business 三类去重权限码。无权限返回空数组，无应用归属的权限不跨应用分发。保留管理台原扁平契约。匿名及客户端凭据不能读取用户授权。
- 复用现有关系，不新增数据库列。通过静态 DTO 和 JSON 源生成支持 Native AOT。

- REQ-006 / SC-006 用户访问令牌和 ID Token 仅含一份角色名数组。空角色和单角色仍为数组。管理台直登与 OAuth 共用签发服务和签发方配置。管理员角色在数组中任意位置均有效，普通用户不能访问管理员接口。

## 调用示例

用户访问令牌和 ID Token 中只使用 roles 字符串数组，例如 ["Editor"]。ASP.NET Core JWT Bearer 消费端使用默认声明映射，将 `roles` 映射为 `ClaimTypes.Role`，业务代码通过标准角色声明和授权 API 读取角色。已有令牌中的角色在重新签发后更新。UserInfo 和权限接口读取数据库当前关系。

```json
[{"clientId":"AdminWebClient","menus":["users"],"buttons":["users.edit"],"business":[]}]
```

管理接口沿用 AdminUser 授权。POST /api/Users/filter 的 search 匹配用户名、显示名、邮箱、电话。roleIds 取任一，organizationId 匹配直属组织，各类条件取交集。POST /api/Roles/filter 的 search 或旧字段 name 匹配名称与描述。

POST /api/Users/roles 接收 userIds 和 roleIds 两个非空数组。分配时跳过已有关系，保留其余角色。PUT /api/Users/{id} 省略 roleIds 时保持原关系，空数组清除，非空数组替换。资料和角色在同一事务中更新。

- REQ-005 / SC-005 对接方可通过 usage.md 第 5 章区分用户令牌、UserInfo 和按应用分组的权限响应，并按 clientId 和权限类别判断授权。

默认受众由 Authentication:Jwt:ValidAudiences 配置，当前为 IAM.SELF。用户访问令牌可用于 IAM 资料和权限查询，授权码会话失效时返回 401。应用权限按当前用户关系计算。
