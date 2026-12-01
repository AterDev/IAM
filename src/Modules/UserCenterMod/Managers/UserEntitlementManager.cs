using Perigon.AspNetCore.Services;
using Share.Exceptions;
using UserCenterMod.Models;

namespace UserCenterMod.Managers;

/// <summary>
/// Manages entitlement assignments and cached entitlement lookups.
/// </summary>
public class UserEntitlementManager(
    AppDbFactory dbContextFactory,
    IUserContext userContext,
    ILogger<UserEntitlementManager> logger,
    CacheService cacheService
) : ManagerBase<DefaultDbContext, UserEntitlement>(dbContextFactory, userContext, logger)
{
    private const int EntitlementCacheSeconds = 2 * 60;
    private readonly CacheService _cacheService = cacheService;

    public override Task<bool> HasPermissionAsync(Guid id) => Task.FromResult(_userContext.IsAdmin);

    public async Task<PageList<UserEntitlementDetailDto>> GetPageAsync(
        UserEntitlementFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        if (filter.UserId == Guid.Empty)
        {
            throw new BusinessException(Localizer.UserCenter_BadRequest, StatusCodes.Status400BadRequest);
        }

        var query = _dbContext.UserEntitlements.Where(item => item.UserId == filter.UserId)
            .OrderBy(item => item.EntitlementDefinition!.EntitlementCode);
        var count = await query.CountAsync(cancellationToken);
        var data = await query.Include(item => item.EntitlementDefinition).Skip((filter.PageIndex.GetValueOrDefault(1) - 1) * filter.PageSize.GetValueOrDefault(20)).Take(filter.PageSize.GetValueOrDefault(20))
            .ToListAsync(cancellationToken);
        return new PageList<UserEntitlementDetailDto> { Count = count, Data = data.Select(ToDetail).ToList(), PageIndex = filter.PageIndex.GetValueOrDefault(1) };
    }

    public async Task<UserEntitlementDetailDto?> GetDetailAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbSet.Include(item => item.EntitlementDefinition)
            .Where(item => item.Id == id).FirstOrDefaultAsync(cancellationToken);
        return entity is null ? null : ToDetail(entity);
    }

    public async Task<UserEntitlementDetailDto> AddAsync(
        Guid userId,
        UserEntitlementAddDto dto,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || dto.EntitlementDefinitionId == Guid.Empty || dto.StartDate == default)
        {
            throw new BusinessException(Localizer.UserCenter_BadRequest, StatusCodes.Status400BadRequest);
        }
        if (dto.ExpirationDate is { } expirationDate && expirationDate <= dto.StartDate)
        {
            throw new BusinessException(Localizer.UserCenter_BadRequest, StatusCodes.Status400BadRequest);
        }
        if (!await _dbContext.Users.Where(item => item.Id == userId).AnyAsync(cancellationToken)
            || !await _dbContext.UserEntitlementDefinitions.Where(item => item.Id == dto.EntitlementDefinitionId).AnyAsync(cancellationToken)
            || await _dbSet.Where(item => item.UserId == userId && item.EntitlementDefinitionId == dto.EntitlementDefinitionId).AnyAsync(cancellationToken))
        {
            throw new BusinessException(Localizer.UserCenter_BadRequest, StatusCodes.Status400BadRequest);
        }

        var entity = new UserEntitlement
        {
            UserId = userId,
            EntitlementDefinitionId = dto.EntitlementDefinitionId,
            ValueLimit = dto.ValueLimit,
            ExpirationDate = dto.ExpirationDate,
            StartDate = dto.StartDate,
        };
        await _dbSet.InsertAsync(entity, cancellationToken);
        await InvalidateCacheAsync(userId);
        return (await GetDetailAsync(entity.Id, cancellationToken))!;
    }

    public async Task<UserEntitlementDetailDto> UpdateAsync(
        Guid id,
        UserEntitlementUpdateDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _dbSet.Where(item => item.Id == id).FirstOrDefaultAsync(cancellationToken)
            ?? throw new BusinessException("NotFound", StatusCodes.Status404NotFound);
        if (dto.StartDate == default || dto.ExpirationDate is { } expirationDate && expirationDate <= dto.StartDate)
        {
            throw new BusinessException(Localizer.UserCenter_BadRequest, StatusCodes.Status400BadRequest);
        }
        var updatedAt = DateTimeOffset.UtcNow;
        await _dbSet.Where(item => item.Id == entity.Id)
            .ExecuteUpdateAsync(update => update
                .Set(item => item.ValueLimit, dto.ValueLimit)
                .Set(item => item.ExpirationDate, dto.ExpirationDate)
                .Set(item => item.StartDate, dto.StartDate)
                .Set(item => item.UpdatedTime, updatedAt), cancellationToken: cancellationToken);
        await InvalidateCacheAsync(entity.UserId);
        return (await GetDetailAsync(id, cancellationToken))!;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbSet.Where(item => item.Id == id).FirstOrDefaultAsync(cancellationToken)
            ?? throw new BusinessException("NotFound", StatusCodes.Status404NotFound);
        await _dbSet.Where(item => item.Id == entity.Id).ExecuteDeleteAsync(cancellationToken: cancellationToken);
        await InvalidateCacheAsync(entity.UserId);
    }

    public async Task<UserEntitlementDetailDto?> GetActiveEntitlementAsync(
        Guid userId,
        string entitlementCode,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(entitlementCode))
        {
            return null;
        }

        var code = entitlementCode.Trim();
        var entitlements = await _cacheService.GetOrCreateWithExpirationAsync(
            GetCacheKey(userId),
            async ct => await GetActiveEntitlementsAsync(userId, ct),
            expiration: EntitlementCacheSeconds,
            cancellation: cancellationToken);
        return entitlements.FirstOrDefault(item => item.EntitlementCode.Equals(code, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<List<UserEntitlementDetailDto>> GetActiveEntitlementsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var entities = await _dbSet.Include(item => item.EntitlementDefinition)
            .Where(item => item.UserId == userId && item.StartDate <= now
                && (item.ExpirationDate == null || item.ExpirationDate > now))
            .ToListAsync(cancellationToken);
        return entities.Select(ToDetail).ToList();
    }

    private Task InvalidateCacheAsync(Guid userId) => _cacheService.RemoveAsync(GetCacheKey(userId));
    private static string GetCacheKey(Guid userId) => $"user-center:entitlements:{userId:N}";

    private static UserEntitlementDetailDto ToDetail(UserEntitlement item) => new()
    {
        Id = item.Id,
        UserId = item.UserId,
        EntitlementDefinitionId = item.EntitlementDefinitionId,
        DisplayName = item.EntitlementDefinition!.DisplayName,
        Description = item.EntitlementDefinition.Description,
        EntitlementCode = item.EntitlementDefinition.EntitlementCode,
        EntitlementType = item.EntitlementDefinition.EntitlementType,
        Unit = item.EntitlementDefinition.Unit,
        ValueLimit = item.ValueLimit,
        CurrentValue = item.CurrentValue,
        ExpirationDate = item.ExpirationDate,
        StartDate = item.StartDate,
        CreatedTime = item.CreatedTime,
        UpdatedTime = item.UpdatedTime,
    };
}
