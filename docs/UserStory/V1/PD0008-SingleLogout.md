# PD0008 单点退出

Angular 与 FastAPI 都能发起 RP-Initiated Logout。IAM 撤销当前用户会话并向 FastAPI 发出签名退出通知。FastAPI 按 sid 撤销登录。资源服务器在每次用户请求时按 `userId + sid` 查询持久化的活跃 IAM 会话，拒绝已退出会话的访问令牌，并每 5 分钟同步一次活动时间。会话校验不使用缓存副本，因此多实例环境中的撤销无需等待缓存传播。Angular 无后端回调地址，资源服务器在用户请求时检查 IAM 会话，拒绝已退出会话的访问令牌。Angular 在恢复焦点或收到 401 后清理状态。再次进入需重新登录。已同意的权限按 [授权策略](PD0011-AuthorizationPolicy.md) 复用。后台退出通知按当前会话的授权码 sid 和授权记录 session_id 确定接收方。

[退出流程](../../Development/V1/第三方应用接入与示例验证.md)
开发示例使用预授权和 prompt=none。无 IAM 会话时回到本地登录页，退出页不自动发起登录。普通测试用户只能查询自身权限。
