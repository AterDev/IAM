namespace IAMMod.Models.AuthorizationPolicyDtos;

public sealed record AuthorizationPolicyItemDto(
    AuthorizationPolicyUpdateDto Values,
    AuthorizationPolicyDetailDto Defaults,
    AuthorizationPolicyDetailDto Effective);
