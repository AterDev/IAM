namespace Perigon.AspNetCore.Abstraction;

public interface IBackgroundTask
{
    /// <summary>
    /// 向通道中添加任务
    /// </summary>
    /// <param name="workItem"></param>
    /// <returns></returns>
    ValueTask QueueBackgroundWorkItemAsync(Func<object, ValueTask> workItem);

    /// <summary>
    /// 从通道中获取任务
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    ValueTask<Func<object, ValueTask>> DequeueAsync(CancellationToken cancellationToken);
}
