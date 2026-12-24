using System;

namespace Perigon.AspNetCore.SourceGeneration;

/// <summary>
/// Manager 类信息
/// </summary>
internal readonly struct ManagerInfo(string fullName) : IEquatable<ManagerInfo>
{
    public string FullName { get; } = fullName;

    public bool Equals(ManagerInfo other) => FullName == other.FullName;

    public override bool Equals(object obj) => obj is ManagerInfo other && Equals(other);

    public override int GetHashCode() => FullName?.GetHashCode() ?? 0;
}
