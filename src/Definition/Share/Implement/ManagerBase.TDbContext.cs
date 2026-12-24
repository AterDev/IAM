namespace Share.Implement;

public abstract class ManagerBase<TDbContext>(TDbContext dbContext, ILogger logger) : ManagerBase(logger)
    where TDbContext : DefaultDbContext
{
    protected readonly TDbContext _dbContext = dbContext;
}
