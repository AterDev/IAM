namespace IAMMod.Services;

/// <summary>
/// Permission seed record.
/// </summary>
public sealed record PermissionSeedDefinition(
    string Code,
    string Name,
    PermissionType Type,
    string? path = null,
    IReadOnlyList<PermissionSeedDefinition>? children = null)
{
    public string? Path { get; init; } = path;
    public IReadOnlyList<PermissionSeedDefinition> Children { get; init; } = children ?? [];
}
