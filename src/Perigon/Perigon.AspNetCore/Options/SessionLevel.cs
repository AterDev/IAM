namespace Perigon.AspNetCore.Options;

/// <summary>
/// 会话限制
/// </summary>
public enum SessionLevel
{
    /// <summary>
    /// 无限制
    /// </summary>
    [Description("None")]
    None,

    /// <summary>
    /// 每个客户端，只允许存在一个有效账号状态
    /// </summary>
    [Description("OnlyClient")]
    OnlyClient,

    /// <summary>
    /// 指在任何客户端，只允许账号在一处生效
    /// </summary>
    [Description("OnlyOne")]
    OnlyOne,
}
