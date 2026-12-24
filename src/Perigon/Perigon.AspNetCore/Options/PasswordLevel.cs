namespace Perigon.AspNetCore.Options;

/// <summary>
/// 密码验证等级
/// </summary>
public enum PasswordLevel
{
    /// <summary>
    /// 最低6位
    /// </summary>
    [Description("Simple")]
    Simple,

    /// <summary>
    /// 最低8位，要求大小写+数字
    /// </summary>
    [Description("Normal")]
    Normal,

    /// <summary>
    /// 最低8位，大小写+特殊字符+数字
    /// </summary>
    [Description("Strict")]
    Strict,
}
