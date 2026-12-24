namespace ApiService.Browser;

internal sealed record PendingMfaState(
    Guid UserId,
    string UserName,
    bool RememberMe,
    string? ReturnUrl,
    DateTimeOffset ExpiresAt,
    bool IsDomainLogin = false);
