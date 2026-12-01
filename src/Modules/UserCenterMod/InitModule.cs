using EntityFramework.AppDbContext;

namespace UserCenterMod;

/// <summary>
/// UserCenterMod 数据初始化入口，当前暂无种子数据。
/// </summary>
public static class InitModule
{
    public static Task InitializeAsync(DefaultDbContext context, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
