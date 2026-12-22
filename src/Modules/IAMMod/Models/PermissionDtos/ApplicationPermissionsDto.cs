using Entity.IAMMod;

namespace IAMMod.Models.PermissionDtos;

public sealed record ApplicationPermissionsDto(string ClientId, string[] Menus, string[] Buttons, string[] Business)
{
    public static List<ApplicationPermissionsDto> GroupByClient(IEnumerable<UserPermissionDto> permissions) =>
        permissions.Where(item => !string.IsNullOrWhiteSpace(item.OwnedClientCode))
            .GroupBy(item => item.OwnedClientCode!, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new ApplicationPermissionsDto(group.Key,
                Codes(group, PermissionType.Menu),
                Codes(group, PermissionType.Button),
                Codes(group, PermissionType.Business)))
            .ToList();

    private static string[] Codes(IEnumerable<UserPermissionDto> permissions, PermissionType type) =>
        permissions.Where(item => item.Type == type).Select(item => item.Code)
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
}
