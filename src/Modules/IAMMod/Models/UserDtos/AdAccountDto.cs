namespace IAMMod.Models.UserDtos;

/// <summary>Verified directory attributes used when provisioning or refreshing an IAM account.</summary>
internal sealed record AdAccountDto(
    Guid ObjectGuid,
    string SamAccountName,
    string UserName,
    string? Email,
    string? DisplayName,
    string? Description,
    string? Position,
    IReadOnlyList<string>? OrganizationalUnits);
