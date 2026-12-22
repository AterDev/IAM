# PD0017 UserInfo 用户资料

V1 · [实施与验证](../../Development/V1/PT0017-UserInfo.md)

- REQ-001 / SC-001：`GET /connect/userinfo` 返回当前用户的 sub。profile 范围允许 name、preferred_username、userName、adUserName、displayName、position、description。email 范围允许 email。无值或未授权字段省略，匿名请求返回 401。
- REQ-002 / SC-002：发现文档、OpenAPI 与管理台客户端保持一致。移除地址、电话、验证标记、个人主页等未使用属性。旧客户端读取 preferredUsername 的地方应改用 preferred_username 或 userName。后续扩展见 [PD0018](PD0018-AccessManagement.md)。profile 范围增加 roles 和 organizations 对象数组，用户令牌另含角色名数组。
