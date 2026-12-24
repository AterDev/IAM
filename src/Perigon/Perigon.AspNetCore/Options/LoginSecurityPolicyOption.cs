namespace Perigon.AspNetCore.Options;

/// <summary>
/// 登录安全策略
/// </summary>
public class LoginSecurityPolicyOption
{
    public const string ConfigPath = "LoginSecurityPolicy";

    /// <summary>
    /// 密码强度
    /// </summary>
    public PasswordLevel PasswordLevel { get; set; } = PasswordLevel.Normal;

    /// <summary>
    /// 是否需要验证码
    /// </summary>
    public bool IsNeedVerifyCode { get; set; }

    /// <summary>
    /// 密码过期时间：月
    /// </summary>
    public int PasswordExpired { get; set; } = 365;

    /// <summary>
    /// 登录失败重试次数
    /// </summary>
    public int LoginRetry { get; set; } = 5;

    /// <summary>
    /// 会话数量限制
    /// </summary>
    public SessionLevel SessionLevel { get; set; } = SessionLevel.None;

    /// <summary>
    /// 会话过期时间
    /// </summary>
    public int SessionExpiredSeconds { get; set; } = 1800;

    /// <summary>
    /// 是否开启密码策略
    /// </summary>
    public bool IsEnable { get; set; }
}
