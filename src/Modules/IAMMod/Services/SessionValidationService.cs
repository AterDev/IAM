namespace IAMMod.Services;

/// <summary>Check persisted revocation on every request, including across IAM replicas.</summary>
public class SessionValidationService(DefaultDbContext dbContext)
{
    private static readonly TimeSpan ActivitySyncInterval = TimeSpan.FromMinutes(5);

    public async Task<bool> ValidateAsync(Guid userId, string sessionId, CancellationToken cancellationToken = default)
    {
        var active = dbContext.LoginSessions
            .Where(item => item.UserId == userId && item.SessionId == sessionId && item.IsActive);
        var session = await active.FirstOrDefaultAsync(cancellationToken);
        if (session is null)
        {
            return false;
        }

        var now = DateTimeOffset.UtcNow;
        if (session.ExpirationTime <= now)
        {
            await active.ExecuteUpdateAsync(update => update
                .Set(item => item.IsActive, false)
                .Set(item => item.UpdatedTime, now.UtcDateTime),
                cancellationToken: cancellationToken);
            return false;
        }

        if (now - session.LastActivityTime >= ActivitySyncInterval)
        {
            var updated = await active.ExecuteUpdateAsync(update => update
                .Set(item => item.LastActivityTime, now)
                .Set(item => item.UpdatedTime, now.UtcDateTime),
                cancellationToken: cancellationToken);
            return updated > 0;
        }

        return true;
    }
}
