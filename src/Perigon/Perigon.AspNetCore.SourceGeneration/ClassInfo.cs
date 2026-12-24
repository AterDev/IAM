using System;

namespace Perigon.AspNetCore.SourceGeneration;

internal readonly struct ClassInfo(string className, string ns) : IEquatable<ClassInfo>
{
    public string ClassName { get; } = className;
    public string Namespace { get; } = ns;

    public bool Equals(ClassInfo other)
    {
        return ClassName == other.ClassName && Namespace == other.Namespace;
    }

    public override bool Equals(object obj) => obj is ClassInfo other && Equals(other);

    public override int GetHashCode()
    {
        return ((ClassName?.GetHashCode() ?? 0) * 31) + (Namespace?.GetHashCode() ?? 0);
    }
}
