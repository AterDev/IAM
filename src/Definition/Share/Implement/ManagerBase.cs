namespace Share.Implement;

public abstract class ManagerBase(ILogger logger)
{
    protected readonly ILogger _logger = logger;
}
