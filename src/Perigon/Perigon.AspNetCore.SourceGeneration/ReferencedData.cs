using System;
using System.Collections.Immutable;
using System.Linq;

namespace Perigon.AspNetCore.SourceGeneration;

/// <summary>
/// 引用程序集的数据
/// </summary>
internal readonly struct ReferencedData(
    ImmutableArray<ManagerInfo> managers,
    ImmutableArray<ModuleInfo> modules
    ) : IEquatable<ReferencedData>
{
    public ImmutableArray<ManagerInfo> Managers { get; } = managers;
    public ImmutableArray<ModuleInfo> Modules { get; } = modules;

    public bool Equals(ReferencedData other)
    {
        return Managers.SequenceEqual(other.Managers) && Modules.SequenceEqual(other.Modules);
    }

    public override bool Equals(object obj) => obj is ReferencedData other && Equals(other);

    public override int GetHashCode()
    {
        var hash = 17;
        foreach (var m in Managers)
        {
            hash = (hash * 31) + m.GetHashCode();
        }
        foreach (var m in Modules)
        {
            hash = (hash * 31) + m.GetHashCode();
        }
        return hash;
    }
}
