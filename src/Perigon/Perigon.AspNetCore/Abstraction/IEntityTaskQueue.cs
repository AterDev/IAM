namespace Perigon.AspNetCore.Abstraction;

public interface IEntityTaskQueue<TEntity>
    where TEntity : class
{
    ValueTask AddItemAsync(TEntity workItem);
    ValueTask<TEntity> DequeueAsync(CancellationToken cancellationToken);
}
